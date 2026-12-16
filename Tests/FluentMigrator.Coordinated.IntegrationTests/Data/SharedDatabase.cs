using SQL.LocalDB.Test;
using TUnit.Core.Interfaces;

namespace FluentMigrator.Coordinator.IntegrationTests.Data
{
    public class SharedDatabase : IAsyncInitializer
    {
        public LocalDb DB { get; private set; }

        public Task InitializeAsync()
        {
            SQL.LocalDB.Test.LocalDb db = new SQL.LocalDB.Test.LocalDb("FluentMigrator.Coordinator.IntegrationTests");
            if (db.CheckExists())
            {
                db.DeleteDatabase();
            }

            db.CreateDatabase();

            this.DB = db;

            return Task.CompletedTask;
        }
    }
}
