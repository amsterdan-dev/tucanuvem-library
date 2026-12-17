using System.Data.Common;
using Freight;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

public sealed class Lab : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    public readonly Probe Sql = new();

    public Lab()
    {
        connection.Open();
        using var db = Open();
        db.Database.EnsureCreated();
        Sql.Commands.Clear();
    }

    public Ledger Open() => new(new DbContextOptionsBuilder<Ledger>()
        .UseSqlite(connection).AddInterceptors(Sql).Options);

    public void Dispose() => connection.Dispose();
}

public sealed class Probe : DbCommandInterceptor
{
    public List<string> Commands { get; } = [];

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData data, InterceptionResult<DbDataReader> result)
    {
        Commands.Add(command.CommandText);
        return result;
    }
}
