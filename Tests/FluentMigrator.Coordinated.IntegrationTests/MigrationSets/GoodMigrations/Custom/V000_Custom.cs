namespace FluentMigrator.Coordinated.IntegrationTests.MigrationSets.GoodMigrations.Custom
{
    [Migration(0, "Custom")]
    [ExecuteAfterBaseVersion(0)]
    public class V000_Custom : ForwardOnlyMigration
    {
        public override void Up()
        {
            Alter.Table("Person")
                .AddColumn("CustomField").AsAnsiString(int.MaxValue).Nullable();
        }
    }
}