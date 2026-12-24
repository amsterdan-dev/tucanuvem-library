var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.RespectRequiredConstructorParameters = true;
    o.SerializerOptions.AllowDuplicateProperties = false;
    o.SerializerOptions.UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow;
});
builder.Services.AddSingleton(_ => Banco.Abrir(builder.Configuration["Dados"] ?? "ingressos"));
builder.Services.AddSingleton<Banco>();
builder.Services.AddSingleton<Bilheteria>();
builder.Services.AddSingleton<Projetor>();
var app = builder.Build();

app.MapGet("/sessoes/{id:guid}",
    async (Guid id, int? minima, Projetor painel, HttpResponse resposta, CancellationToken ct) =>
{
    resposta.Headers.CacheControl = "no-store";
    if (minima is < 0) return Results.BadRequest();
    var mapa = await painel.Ler(id, ct);
    if (minima is int v && mapa.Versao < v)
        return Results.Conflict(new Atraso(mapa.Versao, v));
    return Results.Ok(mapa);
});
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Laboratorio"))
{
    app.MapPost("/sessoes/{id:guid}/projetar",
        (Guid id, Projetor painel, CancellationToken ct) => painel.Avancar(id, ct));
    app.MapPost("/sessoes/{id:guid}/reconstruir",
        (Guid id, Projetor painel, CancellationToken ct) => painel.Avancar(id, ct, refazer: true));
}
app.MapPost("/sessoes/{id:guid}/comandos",
    async (Guid id, Pedido pedido, Bilheteria loja, CancellationToken ct) =>
{
    if (id == Guid.Empty || !pedido.Valido) return Results.BadRequest();
    var recibo = await loja.Executar(id, pedido, ct);
    return recibo is null ? Results.Conflict() : Results.Ok(recibo);
});
app.MapGet("/sessoes/{id:guid}/versoes/{ate:int}",
    async (Guid id, int ate, Banco banco, CancellationToken ct) =>
{
    if (ate < 0) return Results.BadRequest();
    var fatos = await banco.Listar(id, ct, ate: ate);
    var corte = Balanco.Calcular(fatos);
    return corte.Mapa.Versao == ate ? Results.Ok(corte) : Results.NotFound();
});
app.Run();

public partial class Program;
public record Atraso(int Atual, int Minima);
