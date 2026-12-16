using System;
using System.Collections.Generic;
using System.Linq;
using FluentMigrator.Infrastructure;
using FluentMigrator.Runner;

namespace FluentMigrator
{
    /// <summary>
    /// Executes base+custom migrations based on the ExecuteAfterBaseVersion attribute on the custom migrations.
    /// </summary>
    public class CoordinatedMigrationRunner
    {
        private readonly IMigrationRunner baseMigrationRunner;
        private readonly List<IMigrationRunner> coordinatedMigrationRunners;

        public CoordinatedMigrationRunner(
            IMigrationRunner baseMigrationRunner,
            IEnumerable<IMigrationRunner> coordinatedMigrationRunners)
        {
            this.baseMigrationRunner = baseMigrationRunner;
            this.coordinatedMigrationRunners = coordinatedMigrationRunners.ToList();
        }

        public bool MigrateUp(long? version = null)
        {
            var baseMigrations = baseMigrationRunner.MigrationLoader.LoadMigrations();
            var otherRunners = coordinatedMigrationRunners.Select(r => new MigrationRunnerData(r)).ToList();

            foreach (var runner in otherRunners)
            {
                foreach (var migration in runner.Migrations)
                {
                    // Validate that all coordinated migrations have the ExecuteAfterBaseVersion attribute
                    if (!migration.Value.HasTrait(ExecuteAfterBaseVersionAttribute.TraitName))
                    {
                        throw new Exception($"Coordinated migration {migration.Key} is missing an [ExecuteAfterBaseVersion] attribute. All coordinated migrations must specify the base migration version they should execute after.");
                    }

                    // Validate that all the referenced base version for each coordinated migration actually exists in the base migrations
                    long baseVersion = (long)migration.Value.Trait(ExecuteAfterBaseVersionAttribute.TraitName);
                    if (!baseMigrations.ContainsKey(baseVersion))
                    {
                        throw new Exception($"Coordinated migration {migration.Key} specifies ExecuteAfterBaseVersion({baseVersion}), but no base migration with that version exists.");
                    }

                    // Cache the base version for this coordinated migration for later use
                    runner.MigrationBaseVersions[migration.Key] = baseVersion;
                }
            }

            bool executedAnyMigrations = false;
            foreach (var baseMigration in baseMigrations)
            {
                // Check if this base version even needs to run
                if (baseMigration.Key > (version ?? long.MaxValue))
                {
                    break;
                }

                if (baseMigrationRunner.HasMigrationsToApplyUp(baseMigration.Key))
                {
                    baseMigrationRunner.MigrateUp(baseMigration.Key);
                    executedAnyMigrations = true;
                }

                foreach (var coordinatedRunner in otherRunners)
                {
                    foreach (var coordinatedMigration in coordinatedRunner.Migrations)
                    {
                        long baseVersion = coordinatedRunner.MigrationBaseVersions[coordinatedMigration.Key];
                        if (baseVersion == baseMigration.Key)
                        {
                            if (coordinatedRunner.Runner.HasMigrationsToApplyUp(coordinatedMigration.Key))
                            {
                                coordinatedRunner.Runner.MigrateUp(coordinatedMigration.Key);
                                executedAnyMigrations = true;
                            }
                        }
                    }
                }
            }

            return executedAnyMigrations;
        }

        private class MigrationRunnerData
        {
            public MigrationRunnerData(IMigrationRunner runner)
            {
                Runner = runner;
                Migrations = runner.MigrationLoader.LoadMigrations();
            }

            public IMigrationRunner Runner { get; }
            public SortedList<long, IMigrationInfo> Migrations { get; }
            public Dictionary<long, long> MigrationBaseVersions { get; } = new Dictionary<long, long>();
        }
    }
}