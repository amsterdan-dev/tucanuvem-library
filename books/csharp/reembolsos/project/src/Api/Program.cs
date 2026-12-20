using Aplicacao.Comprovantes;
using Aplicacao.Solicitacoes;
using Infra;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(sp =>
    new Banco(sp.GetRequiredService<IConfiguration>()["ArquivoReembolsos"]).Preparar());
builder.Services.AddScoped<IRegistro, Registro>();
builder.Services.AddScoped<Solicitar>();
builder.Services.AddScoped<Extrato>();
builder.Services.AddScoped<IFonte, Pagamentos>();
builder.Services.AddSingleton<IEmissor, DecimalBrasileiro>();
builder.Services.AddScoped<Emitir>();
var app = builder.Build();
app.Services.GetRequiredService<Banco>();

app.UseExceptionHandler(falha => falha.Run(contexto =>
    Results.Problem(statusCode: 500, title: "Falha ao processar a operação.")
        .ExecuteAsync(contexto)));

app.Use(async (contexto, proximo) =>
{
    if (contexto.Request.Path.StartsWithSegments("/meus-reembolsos"))
        contexto.Response.Headers.CacheControl = "no-store";
    await proximo(contexto);
});

app.MapGet("/pronto", () => new { servico = "reembolsos" });

app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo, HttpRequest req, Solicitar caso) =>
{
    var pessoa = Identificar(req);
    if (pessoa is null) return Results.Unauthorized();
    var resposta = caso.Executar(codigo, pessoa, Canal.Http);
    return resposta.Situacao switch
    {
        Situacao.Registrado => Results.Ok(resposta.Item),
        Situacao.Inexistente => Results.NotFound(),
        Situacao.Repetido => Results.Conflict(),
        Situacao.Proibido => Results.StatusCode(403),
        _ => throw new InvalidOperationException()
    };
});

app.MapGet("/meus-reembolsos", (HttpRequest req, Extrato extrato) =>
{
    var pessoa = Identificar(req);
    return pessoa is null ? Results.Unauthorized() : Results.Ok(extrato.Listar(pessoa));
});

app.MapGet("/meus-reembolsos/{codigo:int}/comprovante", (int codigo, HttpRequest req, Emitir emitir) =>
{
    var pessoa = Identificar(req);
    if (pessoa is null) return Results.Unauthorized();
    var texto = emitir.Executar(codigo, pessoa);
    return texto is null ? Results.NotFound() : Results.Text(texto, "text/plain");
});

app.Run();

static string? Identificar(HttpRequest req)
{
    var nome = req.Headers["X-Operador"].ToString();
    return nome is "lia" or "rui" ? nome : null;
}

public partial class Program;
