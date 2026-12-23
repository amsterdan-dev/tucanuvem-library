#:project ../src/Circula.Infrastructure/Circula.Infrastructure.csproj
using Npgsql;

var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Circula");
await using var db = new NpgsqlConnection(connection);
await db.OpenAsync();
await using var index = new NpgsqlCommand("""
    select exists (
        select 1 from pg_index
        where indrelid = 'loans'::regclass
          and indexrelid = to_regclass('ix_loans_borrowed_at')
          and indisvalid and indpred is null and indnkeyatts = 1
          and pg_get_indexdef(indexrelid, 1, true) = 'borrowed_at'
    )
    """, db);
if (await index.ExecuteScalarAsync() is not true)
    throw new InvalidOperationException("Confira o índice de loans(borrowed_at) da segunda migration.");

await using var cmd = new NpgsqlCommand("""
    select count(*) = 3
       and count(*) filter (where returned_at is null) = $6
       and count(*) filter (where id = $1 and book_id = $5 and member_code = $2 and returned_at = $8) = 1
       and count(*) filter (where id = $3 and book_id = $7 and member_code = 'LEITOR-63') = 1
       and count(*) filter (where id = $4 and book_id = $5 and member_code = 'LEITOR-84') = 1
    from loans where book_id in ($5, $7)
    """, db);
cmd.Parameters.AddWithValue(Guid.Parse(args[0]));
cmd.Parameters.AddWithValue(args[1]);
cmd.Parameters.AddWithValue(Guid.Parse(args[2]));
cmd.Parameters.AddWithValue(Guid.Parse(args[3]));
cmd.Parameters.AddWithValue(Guid.Parse(args[4]));
cmd.Parameters.AddWithValue(int.Parse(args[5]));
cmd.Parameters.AddWithValue(Guid.Parse(args[6]));
cmd.Parameters.AddWithValue(DateTimeOffset.Parse(args[7], System.Globalization.CultureInfo.InvariantCulture)
    .ToUniversalTime());
if (await cmd.ExecuteScalarAsync() is not true)
    throw new InvalidOperationException("Confira o leitor e o estado de cada empréstimo.");
Console.WriteLine($"Banco conferido. Três retiradas, {args[5]} em aberto.");
