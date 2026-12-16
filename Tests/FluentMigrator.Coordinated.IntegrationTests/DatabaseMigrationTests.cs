using FluentMigrator.Coordinator.IntegrationTests.Data;
using FluentMigrator.Runner;
using Migrations = FluentMigrator.Coordinated.IntegrationTests.MigrationSets;

namespace FluentMigrator.Coordinator.IntegrationTests
{
    [NotInParallel]
    public partial class DatabaseMigrationTests
    {
        [Test]
        public async Task Executes_All_Base_And_Custom_Migrations()
        {
            var db = new SharedDatabase();
            await db.InitializeAsync();
            var baseRunner = FluentMigratorHelper.CreateRunner<Migrations.GoodMigrations.Base.V000_Base>(db.DB.ConnectionString, "IntegrationTests");
            var customRunner = FluentMigratorHelper.CreateRunner<Migrations.GoodMigrations.Custom.V000_Custom>(db.DB.ConnectionString, "IntegrationTests(Custom)");

            var coordinatedRunner = new CoordinatedMigrationRunner(baseRunner, new List<IMigrationRunner>() { customRunner });
            var result = coordinatedRunner.MigrateUp();
            Assert.Equals(true, result);

            // Verify that the table/columns were created successfully
            using var conn = db.DB.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT PersonID, Name, CustomField, CustomField2 FROM dbo.Person";
            cmd.ExecuteNonQuery();

            // Running again should return false since there are no migrations to run
            result = coordinatedRunner.MigrateUp();
            Assert.Equals(false, result);
        }

        [Test]
        public async Task Executes_New_Custom_Migrations_For_An_Already_Applied_Base_Version()
        {
            var db = new SharedDatabase();
            await db.InitializeAsync();
            var baseRunner = FluentMigratorHelper.CreateRunner<Migrations.GoodMigrations.Base.V000_Base>(db.DB.ConnectionString, "IntegrationTests");
            baseRunner.MigrateUp();

            var customRunner = FluentMigratorHelper.CreateRunner<Migrations.GoodMigrations.Custom.V000_Custom>(db.DB.ConnectionString, "IntegrationTests(Custom)");

            var coordinatedRunner = new CoordinatedMigrationRunner(baseRunner, new List<IMigrationRunner>() { customRunner });
            var result = coordinatedRunner.MigrateUp();
            Assert.Equals(true, result);

            // Verify that the table/columns were created successfully
            using var conn = db.DB.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT PersonID, Name, CustomField, CustomField2 FROM dbo.Person";
            cmd.ExecuteNonQuery();
        }

        [Test]
        public async Task Does_Not_Execute_Migrations_When_Target_Version_Is_Reached()
        {
            var db = new SharedDatabase();
            await db.InitializeAsync();
            var baseRunner = FluentMigratorHelper.CreateRunner<Migrations.GoodMigrations.Base.V000_Base>(db.DB.ConnectionString, "IntegrationTests");
            var customRunner = FluentMigratorHelper.CreateRunner<Migrations.GoodMigrations.Custom.V000_Custom>(db.DB.ConnectionString, "IntegrationTests(Custom)");

            var coordinatedRunner = new CoordinatedMigrationRunner(baseRunner, new List<IMigrationRunner>() { customRunner });
            var result = coordinatedRunner.MigrateUp(-1);
            Assert.Equals(false, result);
        }

        [Test]
        public async Task Fails_When_Custom_Migration_References_A_Missing_Base_Version()
        {
            var db = new SharedDatabase();
            await db.InitializeAsync();
            var baseRunner = FluentMigratorHelper.CreateRunner<Migrations.BadMigrations_MissingBase.Base.V000_Base>(db.DB.ConnectionString, "IntegrationTests");
            var customRunner = FluentMigratorHelper.CreateRunner<Migrations.BadMigrations_MissingBase.Custom.V000_Custom>(db.DB.ConnectionString, "IntegrationTests(Custom)");

            var coordinatedRunner = new CoordinatedMigrationRunner(baseRunner, new List<IMigrationRunner>() { customRunner });
            var ex = Assert.Throws<Exception>(() => coordinatedRunner.MigrateUp());
            Assert.Equals("Coordinated migration 0 specifies ExecuteAfterBaseVersion(10), but no base migration with that version exists.", ex.Message);
        }

        [Test]
        public async Task Fails_When_Custom_Migration_Is_Missing_Attribute()
        {
            var db = new SharedDatabase();
            await db.InitializeAsync();
            var baseRunner = FluentMigratorHelper.CreateRunner<Migrations.BadMigrations_MissingAttribute.Base.V000_Base>(db.DB.ConnectionString, "IntegrationTests");
            var customRunner = FluentMigratorHelper.CreateRunner<Migrations.BadMigrations_MissingAttribute.Custom.V000_Custom>(db.DB.ConnectionString, "IntegrationTests(Custom)");

            var coordinatedRunner = new CoordinatedMigrationRunner(baseRunner, new List<IMigrationRunner>() { customRunner });
            var ex = Assert.Throws<Exception>(() => coordinatedRunner.MigrateUp());
            Assert.Equals("Coordinated migration 0 specifies ExecuteAfterBaseVersion(10), but no base migration with that version exists.", ex.Message);
        }
    }
}