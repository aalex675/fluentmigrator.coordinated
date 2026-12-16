using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.SharedHistory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FluentMigrator.Coordinator.IntegrationTests
{
    public static class FluentMigratorHelper
    {
        public static IMigrationRunner CreateRunner<T>(string connectionString, string owner)
        {
            var versionTableMetaData = CreateDefaultVersionTableMetaData(owner);
            var serviceProvider = FluentMigratorHelper.CreateDefaultServices<T>(connectionString, versionTableMetaData);
            var scope = serviceProvider.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
            return runner;
        }

        /// <summary>
        /// Configure the dependency injection services
        /// </summary>
        public static ServiceProvider CreateDefaultServices<T>(string connectionString, ISharedVersionTableMetaData versionTableMetaData)
        {
            return new ServiceCollection()
                // Add common FluentMigrator services
                .AddFluentMigratorCore()
                .AddSingleton<ISharedVersionTableMetaData>(versionTableMetaData)
                .ConfigureRunner(rb => rb
                    .AddSqlServer()
                    // Set the connection string
                    .WithGlobalConnectionString(connectionString)
                    .WithGlobalCommandTimeout(TimeSpan.Zero)
                    // Define the assembly containing the migrations
                    .ScanIn(typeof(T).Assembly).For.Migrations().For.EmbeddedResources())
                    .Configure<TypeFilterOptions>(o =>
                    {
                        o.Namespace = typeof(T).Namespace;
                        o.NestedNamespaces = true;
                    })
                    // Replace the default VersionLoader with our special 'SharedHistory' one
                    .Replace(new ServiceDescriptor(typeof(IVersionLoader), sp => ActivatorUtilities.CreateInstance<SharedHistoryVersionLoader>(sp), ServiceLifetime.Scoped))
                // Build the service provider
                .BuildServiceProvider(false);
        }

        public static ISharedVersionTableMetaData CreateDefaultVersionTableMetaData(string owner)
        {
            return new SharedVersionTableMetaData()
            {
                OwnerColumnName = "Owner",
                Owner = owner,
                SchemaName = "dbo",
                OwnsSchema = false,
                TableName = "SharedVersionInfo",
            };
        }
    }
}