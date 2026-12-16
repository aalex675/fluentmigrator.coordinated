Extends FluentMigrator with features to support executing migrations that are coordinated with a base version. This is meant for scenarios where you might have a modular architecture where there is a base set of migrations and modules that are self-contained with their own set of migrations that must be coordinated with the base migrations.

## Usage Example
### Base Project Migration
```csharp
// In the base project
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
```

### Module Project Migration
```csharp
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
```

### Enabling shared history (optional)
When executing the migrations, you can also use the included 'SharedHistory' feature so that all migration VersionInfo is stored in a common table:
```csharp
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
        SchemaName = "Shared",
        TableName = "VersionInfo",
    };
}
```

### Executing the coordinated migrations
Use the CoordinatedMigrationRunner to execute the migrations in a coordinated manner:
```csharp
var coordinatedRunner = new CoordinatedMigrationRunner(baseRunner, new List<IMigrationRunner>() { customRunner });
coordinatedRunner.MigrateUp();
```