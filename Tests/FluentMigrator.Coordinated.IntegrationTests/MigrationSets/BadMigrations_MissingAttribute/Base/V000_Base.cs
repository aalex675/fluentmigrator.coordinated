namespace FluentMigrator.Coordinated.IntegrationTests.MigrationSets.BadMigrations_MissingAttribute.Base
{
    [Migration(0, "Base Migration")]
    public class V000_Base : ForwardOnlyMigration
    {
        public override void Up()
        {
            Create.Table("Person")
                .WithColumn("PersonID").AsInt32().PrimaryKey().Identity()
                .WithColumn("Name").AsAnsiString(255).NotNullable();
        }
    }
}