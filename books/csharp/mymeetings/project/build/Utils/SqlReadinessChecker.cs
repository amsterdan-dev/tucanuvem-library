using System;
using System.Threading;
using Dapper;
using Npgsql;

namespace Utils
{
    public static class SqlReadinessChecker
    {
        public static void WaitForPostgres(string connectionString)
        {
            using var connection = new NpgsqlConnection(connectionString);

            const int maxTryCounts = 30;
            var tryCounts = 0;
            while (true)
            {
                tryCounts++;
                try
                {
                    connection.QuerySingle<int>("SELECT 1");
                    Serilog.Log.Information("PostgreSQL started");
                    break;
                }
                catch
                {
                    Serilog.Log.Information("PostgreSQL not ready");
                    if (tryCounts > maxTryCounts)
                    {
                        throw new Exception("PostgreSQL cannot start.");
                    }
                }

                Thread.Sleep(2000);
            }
        }
    }
}