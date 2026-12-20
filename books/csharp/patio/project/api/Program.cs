using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Npgsql;

if (args is ["saude"])
{
    using var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
    var porta = Environment.GetEnvironmentVariable("PORTA") ?? "8080";
    using var r = await cliente.GetAsync($"http://127.0.0.1:{porta}/api/pronta");
    return r.IsSuccessStatusCode ? 0 : 1;
}

var b = WebApplication.CreateBuilder(args);
var nome = b.Configuration["APP"];
if (nome is not ("tarefas" or "catalogo")) throw new Exception("APP inválido");
var revisao = b.Configuration["REVISAO"] ?? "local";
b.Logging.SetMinimumLevel(LogLevel.Warning);
b.Logging.AddFilter("Patio", LogLevel.Information);
b.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 65536);
var conexao = new NpgsqlConnectionStringBuilder("GSS Encryption Mode=Disable")
{
    Host = b.Configuration["BANCO"] ?? "db", Database = nome, Username = "app_" + nome,
    ApplicationName = "patio-" + nome, MaxPoolSize = 8, Timeout = 3, CommandTimeout = 4,
    Password = File.ReadAllText("/run/secrets/senha").Trim()
};
b.Services.AddSingleton(_ => NpgsqlDataSource.Create(conexao.ConnectionString));
b.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.AllowDuplicateProperties = false;
    o.SerializerOptions.UnmappedMemberHandling =
        System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow;
});
var app = b.Build();
app.Urls.Add("http://0.0.0.0:" + (b.Configuration["PORTA"] ?? "8080"));
var opcoes = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
    ForwardLimit = 1
};
opcoes.KnownProxies.Add(IPAddress.Parse(b.Configuration["PROXY"] ?? throw new Exception("PROXY ausente")));
app.UseForwardedHeaders(opcoes);
var sinais = new Sinais();
app.Use(async (ctx, proximo) =>
{
    if (ctx.Request.Path == "/metricas") { await proximo(); return; }
    long inicio = Stopwatch.GetTimestamp();
    string id = Activity.Current?.TraceId.ToString() ?? ctx.TraceIdentifier;
    ctx.Response.Headers["X-Pedido"] = id;
    try { await proximo(); }
    catch (NpgsqlException) when (!ctx.Response.HasStarted)
    {
        ctx.Response.StatusCode = 503;
        app.Logger.LogWarning("Base indisponível {Pedido}", id);
    }
    finally
    {
        var duracao = Stopwatch.GetElapsedTime(inicio);
        sinais.Observar(duracao.TotalSeconds, ctx.Response.StatusCode);
        app.Logger.LogInformation("{Pedido} {App} {Metodo} {Status} {Ms}ms", id, nome,
            ctx.Request.Method, ctx.Response.StatusCode, (int)duracao.TotalMilliseconds);
    }
});

app.MapGet("/api/viva", () => Results.Ok(new { app = nome, revisao }));
app.MapGet("/api/pronta", async (NpgsqlDataSource db, HttpRequest req, CancellationToken ct) =>
{
    await using var cmd = db.CreateCommand("SELECT id FROM patio.itens LIMIT 1");
    await cmd.ExecuteScalarAsync(ct);
    return Results.Ok(new { app = nome, revisao, esquema = req.Scheme });
});
app.MapGet("/api/itens", async (NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var cmd = db.CreateCommand("""
        SELECT i.id, i.nome, c.nome, i.arquivo IS NOT NULL
        FROM patio.itens i JOIN patio.categorias c ON c.id=i.categoria
        ORDER BY i.id DESC LIMIT 100
        """);
    await using var r = await cmd.ExecuteReaderAsync(ct);
    var itens = new List<object>();
    while (await r.ReadAsync(ct))
        itens.Add(new { id=r.GetInt32(0), nome=r.GetString(1), categoria=r.GetString(2), anexo=r.GetBoolean(3) });
    return Results.Ok(new { app = nome, revisao, itens });
});
app.MapPost("/api/itens", async (Entrada e, NpgsqlDataSource db, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(e.Nome) || e.Nome.Length > 90 ||
        string.IsNullOrWhiteSpace(e.Categoria) || e.Categoria.Length > 40) return Results.BadRequest();
    await using var cmd = db.CreateCommand("""
        WITH c AS (
          INSERT INTO patio.categorias(nome) VALUES ($1)
          ON CONFLICT(nome) DO UPDATE SET nome=excluded.nome RETURNING id
        )
        INSERT INTO patio.itens(nome,categoria) SELECT $2,id FROM c RETURNING id
        """);
    cmd.Parameters.AddWithValue(e.Categoria.Trim());
    cmd.Parameters.AddWithValue(e.Nome.Trim());
    int id = (int)(await cmd.ExecuteScalarAsync(ct))!;
    return Results.Json(new { id }, statusCode:201);
});
app.MapPut("/api/itens/{id:int}/arquivo", async (int id, HttpRequest req, NpgsqlDataSource db, CancellationToken ct) =>
{
    if (req.ContentType != "application/octet-stream" || req.ContentLength is not (> 0 and <= 65536))
        return Results.BadRequest();
    using var dados = new MemoryStream();
    await req.Body.CopyToAsync(dados, ct);
    await using var cmd = db.CreateCommand("UPDATE patio.itens SET arquivo=$1 WHERE id=$2");
    cmd.Parameters.AddWithValue(dados.ToArray());
    cmd.Parameters.AddWithValue(id);
    return await cmd.ExecuteNonQueryAsync(ct) == 1 ? Results.NoContent() : Results.NotFound();
});
app.MapGet("/api/itens/{id:int}/arquivo", async (int id, NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var cmd = db.CreateCommand("SELECT arquivo FROM patio.itens WHERE id=$1");
    cmd.Parameters.AddWithValue(id);
    return await cmd.ExecuteScalarAsync(ct) is byte[] dados
        ? Results.File(dados, "application/octet-stream", "anexo.bin") : Results.NotFound();
});
app.MapGet("/metricas", async (NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var cmd = db.CreateCommand("""
        SELECT count(*) FROM pg_stat_activity
        WHERE datname=current_database() AND usename=current_user
        """);
    return Results.Text(sinais.Texto((long)(await cmd.ExecuteScalarAsync(ct))!), "text/plain; version=0.0.4");
});
await app.RunAsync();
return 0;

record Entrada(string? Nome, string? Categoria);
