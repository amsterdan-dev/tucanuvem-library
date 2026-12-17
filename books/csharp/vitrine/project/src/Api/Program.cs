using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Caching.Hybrid;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

if (args is ["conferir"])
{
    Environment.ExitCode = await Conferencia.Executar();
    return;
}

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
builder.Services.AddSingleton<Sinais>();
if (builder.Configuration.GetValue<bool>("Telemetria"))
{
    builder.Services.AddOpenTelemetry()
        .WithTracing(t => t.AddAspNetCoreInstrumentation().AddSource("Vitrine").AddConsoleExporter())
        .WithMetrics(m => m.AddMeter("Vitrine").AddConsoleExporter());
}
if (builder.Configuration["Dados"] is { Length: > 0 } banco)
{
    builder.Services.AddSingleton(_ => Catalogo.Abrir(banco));
    var edicao = new Edicao(builder.Configuration.GetValue<bool>("Nova"));
    builder.Services.AddSingleton(edicao);
    builder.Services.AddSingleton<Catalogo>();
    builder.Services.AddSingleton<IEstoque, Simulador>();
    var lote = builder.Configuration.GetValue("Lote", true);
    builder.Services.AddSingleton(s =>
        new Oferta(s.GetRequiredService<Catalogo>(), s.GetRequiredService<IEstoque>(),
            lote, s.GetRequiredService<Sinais>()));
    var modo = builder.Configuration["Cache"] ?? "off";
    if (modo is not ("local" or "redis" or "off"))
        throw new InvalidOperationException("Modo de cache desconhecido.");
    if (modo == "redis") builder.Services.UsarRedis();
    builder.Services.AddHybridCache();
    builder.Services.AddSingleton<IBusca>(s => modo switch
    {
        "off" => s.GetRequiredService<Oferta>(),
        "local" or "redis" => new Guardada(s.GetRequiredService<Oferta>(),
            s.GetRequiredService<HybridCache>(), edicao.Prefixo(banco), TimeSpan.FromSeconds(5)),
        _ => throw new InvalidOperationException("Modo de cache desconhecido.")
    });
}
else throw new InvalidOperationException("Defina Dados.");
builder.Services.AddHealthChecks().AddCheck<Prontidao>("catalogo",
    timeout: TimeSpan.FromSeconds(2));
int vagas = builder.Configuration.GetValue("Vagas", 8);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddConcurrencyLimiter("buscas", limite =>
    {
        limite.PermitLimit = vagas;
        limite.QueueLimit = 0;
    });
});
builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(8));
var app = builder.Build();
app.UseRouting();
app.UseRateLimiter();
app.MapHealthChecks("/vivo", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/pronto");

app.MapGet("/busca/{loja:int}", async (int loja, IBusca busca, Sinais sinais, CancellationToken ct) =>
{
    if (loja is not (1 or 2)) return Results.BadRequest();
    var itens = await sinais.Medir(busca, loja, ct);
    return Results.Ok(itens);
}).RequireRateLimiting("buscas");

app.Run();
public partial class Program;
