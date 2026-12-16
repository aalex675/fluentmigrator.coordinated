using System;
using System.Collections.Generic;
using System.Data;
using FluentMigrator.Expressions;
using FluentMigrator.Generation;
using FluentMigrator.Model;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Generators;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Runner.Versioning;
using FluentMigrator.Runner.VersionTableInfo;

namespace FluentMigrator.SharedHistory
{
    // This is copied directly from FluentMigrator.Runner.VersionLoader, but just changes:
    //     1. The _processor field to be protected instead of private
    //     2. The CreateVersionInfoInsertionData/LoadVersionInfo/DeleteVersion to be virtual.
    // so that SharedHistoryVersionLoader can access/override them.
    public abstract class VersionLoaderBase : IVersionLoader
    {
        protected readonly IMigrationProcessor _processor;

        private readonly IConventionSet _conventionSet;
        private readonly IQuoter _quoter;
        private bool _versionSchemaMigrationAlreadyRun;
        private bool _versionMigrationAlreadyRun;
        private bool _versionUniqueMigrationAlreadyRun;
        private bool _versionDescriptionMigrationAlreadyRun;
        private IVersionInfo _versionInfo;
        private IMigrationRunnerConventions Conventions { get; set; }

        /// <inheritdoc />
        public IVersionTableMetaData VersionTableMetaData { get; }

        /// <inheritdoc />
        public IMigrationRunner Runner { get; set; }
        /// <inheritdoc />
        public VersionSchemaMigration VersionSchemaMigration { get; }
        /// <inheritdoc />
        public IMigration VersionMigration { get; }
        /// <inheritdoc />
        public IMigration VersionUniqueMigration { get; }
        /// <inheritdoc />
        public IMigration VersionDescriptionMigration { get; }

        /// <inheritdoc />
        public VersionLoaderBase(
            IProcessorAccessor processorAccessor,
            IGeneratorAccessor generatorAccessor,
            IConventionSet conventionSet,
            IMigrationRunnerConventions conventions,
            IVersionTableMetaData versionTableMetaData,
            IMigrationRunner runner)
        {
            _conventionSet = conventionSet;
            _processor = processorAccessor.Processor;
            _quoter = generatorAccessor.Generator.Quoter;

            Runner = runner;

            Conventions = conventions;
            VersionTableMetaData = versionTableMetaData;
            VersionMigration = new VersionMigration(VersionTableMetaData);
            VersionSchemaMigration = new VersionSchemaMigration(VersionTableMetaData);
            VersionUniqueMigration = new VersionUniqueMigration(VersionTableMetaData);
            VersionDescriptionMigration = new VersionDescriptionMigration(VersionTableMetaData);

            LoadVersionInfo();
        }

        /// <inheritdoc />
        public void UpdateVersionInfo(long version)
        {
            UpdateVersionInfo(version, null);
        }

        /// <inheritdoc />
        public void UpdateVersionInfo(long version, string description)
        {
            var dataExpression = new InsertDataExpression();
            dataExpression.Rows.Add(CreateVersionInfoInsertionData(version, description));
            dataExpression.TableName = VersionTableMetaData.TableName;
            dataExpression.SchemaName = VersionTableMetaData.SchemaName;

            dataExpression.ExecuteWith(_processor);
        }

        /// <inheritdoc />
        public IVersionTableMetaData GetVersionTableMetaData()
        {
            return VersionTableMetaData;
        }

        /// <inheritdoc />
        protected virtual InsertionDataDefinition CreateVersionInfoInsertionData(long version, string description)
        {
            object appliedOnValue;

            if (_quoter is null)
            {
                appliedOnValue = DateTime.UtcNow;
            }
            else
            {
                string quotedCurrentDate = null;
                try
                {
                    quotedCurrentDate = _quoter.QuoteValue(SystemMethods.CurrentUTCDateTime);
                }
                catch
                {
                    // Swallow exception - some IQuoter implementations do not support system method CurrentUTCDateTime
                }
                finally
                {
                    // Default to using DateTime if no system method could be obtained
                    appliedOnValue = string.IsNullOrWhiteSpace(quotedCurrentDate)
                        ? (object)DateTime.UtcNow
                        : RawSql.Insert(quotedCurrentDate);
                }
            }

            return new InsertionDataDefinition
                       {
                           new KeyValuePair<string, object>(VersionTableMetaData.ColumnName, version),
                           new KeyValuePair<string, object>(VersionTableMetaData.AppliedOnColumnName, appliedOnValue),
                           new KeyValuePair<string, object>(VersionTableMetaData.DescriptionColumnName, description),
                       };
        }

        /// <inheritdoc />
        public IVersionInfo VersionInfo
        {
            get => _versionInfo;
            set => _versionInfo = value ?? throw new ArgumentException("Cannot set VersionInfo to null");
        }

        /// <inheritdoc />
        public bool AlreadyCreatedVersionSchema => string.IsNullOrEmpty(VersionTableMetaData.SchemaName) ||
            _processor.SchemaExists(VersionTableMetaData.SchemaName);

        /// <inheritdoc />
        public bool AlreadyCreatedVersionTable => _processor.TableExists(VersionTableMetaData.SchemaName, VersionTableMetaData.TableName);

        /// <summary>
        /// Gets a value indicating whether this version loader had to create the schema for the version table
        /// </summary>
        /// <remarks>
        /// The schema is created while the version loader is being constructed, so a live existence check
        /// such as <see cref="AlreadyCreatedVersionSchema"/> cannot tell a pre-existing schema from one this
        /// loader just created. This property keeps that distinction.
        /// </remarks>
        public bool HasCreatedVersionSchema => _versionSchemaMigrationAlreadyRun;

        /// <summary>
        /// Gets a value indicating whether this version loader had to create the version table
        /// </summary>
        /// <remarks>
        /// The table is created while the version loader is being constructed, so a live existence check
        /// such as <see cref="AlreadyCreatedVersionTable"/> cannot tell a pre-existing table from one this
        /// loader just created. This property keeps that distinction.
        /// </remarks>
        public bool HasCreatedVersionTable => _versionMigrationAlreadyRun;

        /// <inheritdoc />
        public bool AlreadyMadeVersionUnique => _processor.ColumnExists(VersionTableMetaData.SchemaName, VersionTableMetaData.TableName, VersionTableMetaData.AppliedOnColumnName);

        /// <inheritdoc />
        public bool AlreadyMadeVersionDescription => _processor.ColumnExists(VersionTableMetaData.SchemaName, VersionTableMetaData.TableName, VersionTableMetaData.DescriptionColumnName);

        /// <inheritdoc />
        public bool OwnsVersionSchema => VersionTableMetaData.OwnsSchema;

        /// <inheritdoc />
        public virtual void LoadVersionInfo()
        {
            if (!AlreadyCreatedVersionSchema && !_versionSchemaMigrationAlreadyRun)
            {
                Runner.Up(VersionSchemaMigration);
                _versionSchemaMigrationAlreadyRun = true;
            }

            if (!AlreadyCreatedVersionTable && !_versionMigrationAlreadyRun)
            {
                Runner.Up(VersionMigration);
                _versionMigrationAlreadyRun = true;
            }

            if (!AlreadyMadeVersionUnique && !_versionUniqueMigrationAlreadyRun)
            {
                Runner.Up(VersionUniqueMigration);
                _versionUniqueMigrationAlreadyRun = true;
            }

            if (!AlreadyMadeVersionDescription && !_versionDescriptionMigrationAlreadyRun)
            {
                Runner.Up(VersionDescriptionMigration);
                _versionDescriptionMigrationAlreadyRun = true;
            }

            _versionInfo = new VersionInfo();

            if (!AlreadyCreatedVersionTable) return;

            var dataSet = _processor.ReadTableData(VersionTableMetaData.SchemaName, VersionTableMetaData.TableName);
            foreach (DataRow row in dataSet.Tables[0].Rows)
            {
                _versionInfo.AddAppliedMigration(long.Parse(row[VersionTableMetaData.ColumnName].ToString()));
            }
        }

        /// <inheritdoc />
        public void RemoveVersionTable()
        {
            var expression = new DeleteTableExpression { TableName = VersionTableMetaData.TableName, SchemaName = VersionTableMetaData.SchemaName };
            expression.ExecuteWith(_processor);

            if (OwnsVersionSchema && !string.IsNullOrEmpty(VersionTableMetaData.SchemaName))
            {
                var schemaExpression = new DeleteSchemaExpression { SchemaName = VersionTableMetaData.SchemaName };
                schemaExpression.ExecuteWith(_processor);
            }
        }

        /// <inheritdoc />
        public virtual void DeleteVersion(long version)
        {
            var expression = new DeleteDataExpression { TableName = VersionTableMetaData.TableName, SchemaName = VersionTableMetaData.SchemaName };
            expression.Rows.Add(new DeletionDataDefinition
                                    {
                                        new KeyValuePair<string, object>(VersionTableMetaData.ColumnName, version)
                                    });
            expression.ExecuteWith(_processor);
        }
    }
}