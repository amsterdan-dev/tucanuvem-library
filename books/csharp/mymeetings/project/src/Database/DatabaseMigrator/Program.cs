using DbUp;
using DbUp.ScriptProviders;
using Npgsql;
using Serilog;
using Serilog.Formatting.Compact;

namespace DatabaseMigrator
{
    public class Program
    {
        public static int Main(string[] args)
        {
            var logsPath = Path.Combine("logs", "migration-logs");

            ILogger logger = new LoggerConfiguration()
                .WriteTo.Console()
                .WriteTo.File(new CompactJsonFormatter(), logsPath)
                .CreateLogger();

            logger.Information("Logger configured. Starting migration...");

            var connectionString = args.Length == 2
                ? args[0]
                : Environment.GetEnvironmentVariable("MYMEETINGS_MIGRATIONS_CONNECTION");

            if (args.Length is < 1 or > 2 || string.IsNullOrWhiteSpace(connectionString))
            {
                logger.Error("Set MYMEETINGS_MIGRATIONS_CONNECTION and pass the path to the migration scripts.");
                return -1;
            }

            var scriptsPath = args[^1];

            if (!Directory.Exists(scriptsPath))
            {
                logger.Information($"Directory {scriptsPath} does not exist");

                return -1;
            }

            using (var connection = new NpgsqlConnection(connectionString))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "CREATE SCHEMA IF NOT EXISTS app";
                command.ExecuteNonQuery();
            }

            var serilogUpgradeLog = new SerilogUpgradeLog(logger);

            var upgrader =
                DeployChanges.To
                    .PostgresqlDatabase(connectionString)
                    .WithScriptsFromFileSystem(scriptsPath, new FileSystemScriptOptions
                    {
                        IncludeSubDirectories = true
                    })
                    .LogTo(serilogUpgradeLog)
                    .JournalToPostgresqlTable("app", "migrationsjournal")
                    .WithTransactionPerScript()
                    .Build();

            var result = upgrader.PerformUpgrade();

            if (!result.Successful)
            {
                logger.Information("Migration failed");

                return -1;
            }

            logger.Information("Migration successful");

            return 0;
        }
    }
}
