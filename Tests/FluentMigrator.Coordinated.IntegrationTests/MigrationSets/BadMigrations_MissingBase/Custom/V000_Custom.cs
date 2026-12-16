namespace FluentMigrator.Coordinated.IntegrationTests.MigrationSets.BadMigrations_MissingBase.Custom
{
    [Migration(0, "Custom")]
    [ExecuteAfterBaseVersion(10)]
    public class V000_Custom : ForwardOnlyMigration
    {
        public override void Up()
        {
            Alter.Table("Person")
                .AddColumn("CustomField").AsAnsiString(int.MaxValue).Nullable();
        }
    }
}