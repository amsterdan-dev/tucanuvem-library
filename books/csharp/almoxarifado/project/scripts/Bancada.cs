#:property PublishAot=false
#:project ../src/Estoque/Estoque.csproj
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;

// Prova editorial em banco exclusivo da reconstrução.
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
var ct = timeout.Token;
var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Estoque");
await using var db = new NpgsqlConnection(connection);
await db.OpenAsync(ct);

async Task<object?> Scalar(string sql)
{
    await using var cmd = new NpgsqlCommand(sql, db);
    return await cmd.ExecuteScalarAsync(ct);
}

if (args is ["antes"])
{
    if (await Scalar("SELECT shelf IS NULL FROM parts WHERE code='ANEL-42'") is not true)
        throw new Exception("Falta a peça antiga sem prateleira.");
    await Scalar("INSERT INTO parts(code,balance,shelf) VALUES ('RESERVADA-14',1,'C-14')");
    return;
}
if (args is ["depois"])
{
    if (await Scalar("""
        SELECT (SELECT shelf FROM parts WHERE code='ANEL-42')='PENDENTE'
           AND (SELECT shelf FROM parts WHERE code='RESERVADA-14')='C-14'
           AND NOT EXISTS (SELECT FROM parts WHERE shelf IS NULL)
        """) is not true)
        throw new Exception("Conversão incompleta ou etiqueta perdida.");
    Console.WriteLine("OK — peça antiga convertida e C-14 preservada");
    return;
}

using var api = new HttpClient { BaseAddress = new Uri(args.Single()) };
await using var observer = new NpgsqlConnection(connection);
await observer.OpenAsync(ct);
await Dispute(balance: 1, secondQuantity: 1);
await Dispute(balance: 3, secondQuantity: 2);

async Task Dispute(int balance, int secondQuantity)
{
    var operation = Guid.NewGuid();
    using var created = await api.PostAsJsonAsync("/pecas", new { code = $"D-{operation:N}", balance }, ct);
    created.EnsureSuccessStatusCode();
    var item = await created.Content.ReadFromJsonAsync<JsonElement>(ct);
    int id = item.GetProperty("id").GetInt32();

    async Task<int> Send(int quantity)
    {
        using var response = await api.PostAsJsonAsync($"/pecas/{id}/pedidos", new { operation, quantity }, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.Conflict) return 0;
        if (response.StatusCode != System.Net.HttpStatusCode.OK)
            throw new Exception($"Pedido concorrente recebeu {(int)response.StatusCode}.");
        var r = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        if (r.GetProperty("operation").GetGuid() != operation || r.GetProperty("partId").GetInt32() != id ||
            r.GetProperty("quantity").GetInt32() != quantity)
            throw new Exception("Recibo divergente.");
        return quantity;
    }

    await using var tx = await db.BeginTransactionAsync(ct);
    await Scalar($"SELECT id FROM parts WHERE id={id} FOR UPDATE");
    var first = Send(1);
    var second = Send(secondQuantity);
    // Cada leitura do observador usa uma transação nova, fora do bloqueio.
    await using var waiting = new NpgsqlCommand("""
        SELECT count(*) FROM pg_stat_activity
        WHERE datname=current_database() AND application_name='prova12'
          AND state='active' AND wait_event_type='Lock' AND query LIKE 'UPDATE parts%'
        """, observer);
    while (await waiting.ExecuteScalarAsync(ct) is not 2L)
    {
        if (first.IsCompleted || second.IsCompleted)
            throw new Exception("Um pedido terminou antes da disputa.");
        await Task.Delay(30, ct);
    }
    await tx.CommitAsync(ct);
    var results = await Task.WhenAll(first, second);
    int expected = secondQuantity == 1 ? 2 : 1;
    if (results.Count(n => n > 0) != expected)
        throw new Exception($"Esperava {expected} confirmações, recebi [{string.Join(",", results)}].");
    int accepted = results.Max();
    if (await Scalar($"""
        SELECT balance={balance - accepted} AND (SELECT count(*) FROM withdrawals WHERE part_id={id})=1
           AND EXISTS (SELECT FROM withdrawals WHERE part_id={id} AND operation='{operation}' AND quantity={accepted})
        FROM parts WHERE id={id}
        """) is not true)
        throw new Exception("Saldo ou saída incorreta.");
    Console.WriteLine($"OK — dois débitos bloqueados, confirmações={expected}, uma saída de {accepted}");
}
