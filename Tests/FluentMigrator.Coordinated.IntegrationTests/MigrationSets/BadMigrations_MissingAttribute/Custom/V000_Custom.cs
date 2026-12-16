namespace FluentMigrator.Coordinated.IntegrationTests.MigrationSets.BadMigrations_MissingAttribute.Custom
{
    [Migration(0, "Custom")]
    public class V000_Custom : ForwardOnlyMigration
    {
        public override void Up()
        {
            Alter.Table("Person")
                .AddColumn("CustomField").AsAnsiString(int.MaxValue).Nullable();
        }
    }
}