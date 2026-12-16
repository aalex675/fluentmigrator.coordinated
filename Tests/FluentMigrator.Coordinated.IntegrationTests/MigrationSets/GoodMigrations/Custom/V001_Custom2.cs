namespace FluentMigrator.Coordinated.IntegrationTests.MigrationSets.GoodMigrations.Custom
{
    [Migration(1, "Custom")]
    [ExecuteAfterBaseVersion(0)]
    public class V001_Custom2 : ForwardOnlyMigration
    {
        public override void Up()
        {
            Alter.Table("Person")
                .AddColumn("CustomField2").AsAnsiString(int.MaxValue).Nullable();
        }
    }
}