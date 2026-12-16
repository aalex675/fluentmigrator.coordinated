using System.Collections.Generic;
using System.Data;
using FluentMigrator.Expressions;
using FluentMigrator.Model;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Generators;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Runner.Versioning;

namespace FluentMigrator.SharedHistory
{
    /// <summary>
    /// Extends the standard VersionLoader to support a version table that is shared by multiple migration runners,
    /// each of which has an "owner" that is stored in the version table.
    /// </summary>
    public class SharedHistoryVersionLoader : VersionLoaderBase
    {
        private bool _versionSchemaMigrationAlreadyRun;
        private bool _versionMigrationAlreadyRun;
        private bool _versionUniqueMigrationAlreadyRun;
        private bool _versionDescriptionMigrationAlreadyRun;
        private bool _versionOwnerMigrationAlreadyRun;

        public SharedHistoryVersionLoader(
            IProcessorAccessor processorAccessor,
            IGeneratorAccessor generatorAccessor,
            IConventionSet conventionSet,
            IMigrationRunnerConventions conventions,
            ISharedVersionTableMetaData versionTableMetaData,
            IMigrationRunner runner)
            : base(processorAccessor, generatorAccessor, conventionSet, conventions, versionTableMetaData, runner)
        {
            this.SharedVersionTableMetaData = versionTableMetaData;
        }

        public ISharedVersionTableMetaData SharedVersionTableMetaData { get; }
        public IMigration VersionOwnerMigration { get; private set; }

        public bool AlreadyMadeVersionOwner => _processor.ColumnExists(VersionTableMetaData.SchemaName, VersionTableMetaData.TableName, (VersionTableMetaData as ISharedVersionTableMetaData).OwnerColumnName);

        protected override InsertionDataDefinition CreateVersionInfoInsertionData(long version, string description)
        {
            var def = base.CreateVersionInfoInsertionData(version, description);
            def.Add(new KeyValuePair<string, object>(SharedVersionTableMetaData.OwnerColumnName, SharedVersionTableMetaData.Owner));
            return def;
        }

        public override void LoadVersionInfo()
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

            var sharedVersionTableMetaData = VersionTableMetaData as ISharedVersionTableMetaData;
            if (!AlreadyMadeVersionOwner && !_versionOwnerMigrationAlreadyRun)
            {
                if (VersionOwnerMigration == null)
                {
                    VersionOwnerMigration = new VersionOwnerMigration(sharedVersionTableMetaData);
                }

                Runner.Up(VersionOwnerMigration);
                _versionOwnerMigrationAlreadyRun = true;
            }

            var versionInfo = new VersionInfo();

            if (!AlreadyCreatedVersionTable) return;

            var dataSet = _processor.ReadTableData(VersionTableMetaData.SchemaName, VersionTableMetaData.TableName);
            foreach (DataRow row in dataSet.Tables[0].Rows)
            {
                var owner = row[sharedVersionTableMetaData.OwnerColumnName].ToString();
                if (owner == sharedVersionTableMetaData.Owner)
                {
                    versionInfo.AddAppliedMigration(long.Parse(row[VersionTableMetaData.ColumnName].ToString()));
                }
            }

            VersionInfo = versionInfo;
        }

        public override void DeleteVersion(long version)
        {
            var expression = new DeleteDataExpression { TableName = VersionTableMetaData.TableName, SchemaName = VersionTableMetaData.SchemaName };
            expression.Rows.Add(new DeletionDataDefinition
                                    {
                                        new KeyValuePair<string, object>(SharedVersionTableMetaData.OwnerColumnName, SharedVersionTableMetaData.Owner),
                                        new KeyValuePair<string, object>(VersionTableMetaData.ColumnName, version)
                                    });
            expression.ExecuteWith(_processor);
        }
    }
}