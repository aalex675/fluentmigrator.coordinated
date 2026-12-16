using FluentMigrator.Runner.VersionTableInfo;

namespace FluentMigrator.SharedHistory
{
    public interface ISharedVersionTableMetaData : IVersionTableMetaData
    {
        /// <summary>
        /// Gets the name of the column used to store the owner of the migration in the shared version table.
        /// </summary>
        string OwnerColumnName { get; }

        /// <summary>
        /// Gets the name of the Owner of the set of migrations being managed by this instance of the migration runner.
        /// </summary>
        string Owner { get; }
    }
}