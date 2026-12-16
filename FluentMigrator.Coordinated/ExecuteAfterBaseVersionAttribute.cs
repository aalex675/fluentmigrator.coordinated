using System;

namespace FluentMigrator
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class ExecuteAfterBaseVersionAttribute : MigrationTraitAttribute
    {
        public const string TraitName = "ExecuteAfter";

        public ExecuteAfterBaseVersionAttribute(long executeAfterVersion)
            : base(TraitName, executeAfterVersion)
        {
        }
    }
}