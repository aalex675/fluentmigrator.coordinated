namespace FluentMigrator.SharedHistory
{
    public class SharedVersionTableMetaData : ISharedVersionTableMetaData
    {
        /// <inheritdoc />
        public string OwnerColumnName { get; set; }

        /// <inheritdoc />
        public string Owner { get; set; }

        /// <inheritdoc />
        public virtual string SchemaName { get; set; }

        /// <inheritdoc />
        public virtual string TableName { get; set; } = "VersionInfo";

        /// <inheritdoc />
        public virtual string ColumnName { get; set; } = "Version";

        /// <inheritdoc />
        public virtual string UniqueIndexName { get; set; } = "UC_Version";

        /// <inheritdoc />
        public virtual string AppliedOnColumnName { get; set; } = "AppliedOn";

        /// <inheritdoc />
        public bool CreateWithPrimaryKey { get; set; } = false;

        /// <inheritdoc />
        public virtual string DescriptionColumnName { get; set; } = "Description";

        /// <inheritdoc />
        public virtual bool OwnsSchema { get; set; } = true;
    }
}