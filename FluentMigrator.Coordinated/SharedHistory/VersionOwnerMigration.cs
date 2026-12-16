namespace FluentMigrator.SharedHistory
{
    /// <summary>
    /// Represents a migration that adds or removes an owner column to the version table.
    /// </summary>
    /// <remarks>
    /// This migration is responsible for modifying the version table schema by adding an
    /// owner column or removing it, depending on the migration direction.
    /// </remarks>
    public class VersionOwnerMigration : Migration
    {
        private readonly ISharedVersionTableMetaData _versionTableMeta;

        /// <summary>
        /// Initializes a new instance of the <see cref="FluentMigrator.Runner.Versioning.VersionDescriptionMigration"/> class.
        /// </summary>
        /// <param name="versionTableMeta">
        /// The metadata for the version table, which provides details about the schema, table, and columns
        /// used to store migration version information.
        /// </param>
        /// <remarks>
        /// This constructor sets up the migration to modify the version table schema by adding or removing
        /// a description column, depending on the migration direction.
        /// </remarks>
        public VersionOwnerMigration(ISharedVersionTableMetaData versionTableMeta)
        {
            _versionTableMeta = versionTableMeta;
        }

        /// <inheritdoc />
        public override void Up()
        {
            Alter.Table(_versionTableMeta.TableName).InSchema(_versionTableMeta.SchemaName)
                .AddColumn(_versionTableMeta.OwnerColumnName).AsString(100);

            Delete.Index(_versionTableMeta.UniqueIndexName).OnTable(_versionTableMeta.TableName).InSchema(_versionTableMeta.SchemaName);
            Create.Index(_versionTableMeta.UniqueIndexName).OnTable(_versionTableMeta.TableName).InSchema(_versionTableMeta.SchemaName)
                .OnColumn(_versionTableMeta.ColumnName).Ascending()
                .OnColumn(_versionTableMeta.OwnerColumnName).Ascending()
                .WithOptions().Unique()
                .WithOptions().Clustered();
        }

        /// <inheritdoc />
        public override void Down()
        {
            Delete.Column(_versionTableMeta.OwnerColumnName)
                .FromTable(_versionTableMeta.TableName).InSchema(_versionTableMeta.SchemaName);
        }
    }
}