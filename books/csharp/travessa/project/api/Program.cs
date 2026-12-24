using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Security.Cryptography.X509Certificates;
using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Npgsql;

if (args is ["saude"])
{
    using var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
    var porta = Environment.GetEnvironmentVariable("PORTA") ?? "8080";
    using var r = await cliente.GetAsync($"http://{Environment.GetEnvironmentVariable("ESCUTA") ?? "127.0.0.1"}:{porta}/api/pronta");
    return r.IsSuccessStatusCode ? 0 : 1;
}

var b = WebApplication.CreateBuilder(args);
var no=b.Configuration["NO"] ?? "app01";
var nome = b.Configuration["APP"] ?? "tarefas";
if (nome is not ("tarefas" or "catalogo")) throw new Exception("APP inválido");
var revisao = b.Configuration["REVISAO"] ?? "local";
b.Logging.SetMinimumLevel(LogLevel.Warning);
b.Logging.AddFilter("Patio", LogLevel.Information);
b.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 65536);
var conexao = new NpgsqlConnectionStringBuilder("GSS Encryption Mode=Disable")
{
    Host = b.Configuration["BANCO"] ?? "127.0.0.1", Port=b.Configuration.GetValue("PGPORT",5432), Database = nome, Username = "app_" + nome,
    ApplicationName = "travessa-" + no, MaxPoolSize = 4, Timeout = 3, CommandTimeout = 4,
    Password = File.ReadAllText("/run/lab/app").Trim()
};
b.Services.AddSingleton(_ => NpgsqlDataSource.Create(conexao.ConnectionString));
var protetor=b.Services.AddDataProtection().SetApplicationName("Travessa");
if(b.Configuration["CHAVES"] is string pasta)
    protetor.PersistKeysToFileSystem(new DirectoryInfo(pasta)).ProtectKeysWithCertificate(
        X509CertificateLoader.LoadPkcs12FromFile("/run/lab/anel.pfx", ""));
else protetor.UseEphemeralDataProtectionProvider();
if(b.Configuration["REDIS"] is {Length: >0} redis)
    b.Services.AddStackExchangeRedisCache(o=>o.Configuration=redis+(File.Exists("/run/lab/cache") ? ",password="+File.ReadAllText("/run/lab/cache").Trim() : ""));
else b.Services.AddDistributedMemoryCache();
if(b.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] is {Length: >0})
    b.Services.AddOpenTelemetry().ConfigureResource(r=>r.AddService("travessa-"+no))
        .WithTracing(t=>t.AddAspNetCoreInstrumentation().AddSource("Npgsql").AddOtlpExporter());
var app = b.Build();
app.Urls.Add("http://" + (b.Configuration["ESCUTA"] ?? "127.0.0.1") + ":" + (b.Configuration["PORTA"] ?? "8080"));
var opcoes = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
    ForwardLimit = 1
};
foreach (var ip in (b.Configuration["PROXY"] ?? throw new Exception("PROXY ausente")).Split(','))
    opcoes.KnownProxies.Add(IPAddress.Parse(ip));
app.UseForwardedHeaders(opcoes);
var sinais = new Sinais();
app.Use(async (ctx, proximo) =>
{
    if (ctx.Request.Path == "/metricas") { await proximo(); return; }
    long inicio = Stopwatch.GetTimestamp();
    string id = Activity.Current?.TraceId.ToString() ?? ctx.TraceIdentifier;
    ctx.Response.Headers["X-Pedido"] = id;
    ctx.Response.Headers["X-No"] = no;
    try { await proximo(); }
    catch (NpgsqlException) when (!ctx.Response.HasStarted)
    {
        ctx.Response.StatusCode = 503;
        app.Logger.LogWarning("Base indisponível {Pedido}", id);
    }
    catch (Exception e) when (!ctx.Response.HasStarted && ctx.Request.Path == "/api/sessao"
        && e is StackExchange.Redis.RedisException or TimeoutException)
    {
        ctx.Response.StatusCode = 503;
        app.Logger.LogWarning("Cache indisponível {Pedido}", id);
    }
    finally
    {
        var duracao = Stopwatch.GetElapsedTime(inicio);
        sinais.Observar(duracao.TotalSeconds, ctx.Response.StatusCode);
        app.Logger.LogInformation("{Pedido} {App} {Metodo} {Status} {Ms}ms", id, no,
            ctx.Request.Method, ctx.Response.StatusCode, (int)duracao.TotalMilliseconds);
    }
});

app.MapGet("/api/viva", () => Results.Ok(new { app = nome, revisao }));
app.MapGet("/api/pronta", async (NpgsqlDataSource db, HttpRequest req, CancellationToken ct) =>
{
    if (revisao == "defeito") return Results.StatusCode(503);
    await using var cmd = db.CreateCommand("SELECT id FROM patio.itens LIMIT 1");
    await cmd.ExecuteScalarAsync(ct);
    return Results.Ok(new { app = nome, no, revisao, esquema = req.Scheme });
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
    return Results.Ok(new { app = nome, no, revisao, itens });
});
app.MapPost("/api/itens", Tarefas.Criar);
Sessoes.Mapear(app);
app.MapGet("/api/espera", async (NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var cmd=db.CreateCommand("SELECT pg_sleep(0.35)");
    await cmd.ExecuteNonQueryAsync(ct);
    return Results.Ok(new { no });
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
        WHERE datname=current_database() AND usename=current_user AND application_name=current_setting('application_name')
        """);
    return Results.Text(sinais.Texto((long)(await cmd.ExecuteScalarAsync(ct))!), "text/plain; version=0.0.4");
});
await app.RunAsync();
return 0;

record Entrada(string? Nome, string? Categoria);
