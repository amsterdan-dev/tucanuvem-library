using Aplicacao;
using Dados;
using Execucao;
using Orcamentos;

var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.AllowDuplicateProperties = false;
    o.SerializerOptions.RespectRequiredConstructorParameters = true;
    o.SerializerOptions.RespectNullableAnnotations = true;
});
builder.Services.AddSingleton(services =>
{
    var config = services.GetRequiredService<IConfiguration>();
    return new Banco(config["ArquivoOficina"] ?? Path.Combine(Path.GetTempPath(), "oficina.db"));
});
builder.Services.AddScoped<IAtendimentos, Arquivo>();
builder.Services.AddScoped<Recepcao>();
builder.Services.AddScoped<Painel>();
var app = builder.Build();
app.Services.GetRequiredService<Banco>().Preparar();

app.MapGet("/pronto", () => new { servico = "oficina" });
var casos = app.MapGroup("/atendimentos");
casos.MapPost("/", (Pedido pedido, Recepcao balcao) => Executar(() =>
{
    var estado = balcao.Abrir(new Escopo(pedido.Servico, pedido.Centavos));
    return Results.Created($"/atendimentos/{estado.Id}", estado);
}));
casos.MapGet("/{id:guid}", (Guid id, Recepcao balcao) =>
    Executar(() => Results.Ok(balcao.Consultar(id))));
casos.MapPost("/{id:guid}/aceites", (Guid id, Aceite entrada, Recepcao balcao) =>
    entrada.Versao <= 0 ? Results.BadRequest() :
        Executar(() => Results.Ok(balcao.Aceitar(id, entrada.Versao))));
casos.MapPost("/{id:guid}/pareceres", (Guid id, Parecer entrada, Recepcao balcao) =>
    Executar(() => Results.Ok(balcao.Receber(id, entrada))));
casos.MapPost("/{id:guid}/revisoes", (Guid id, Revisao entrada, Recepcao balcao) =>
    entrada.Versao <= 0 ? Results.BadRequest() :
        Executar(() => Results.Ok(balcao.Revisar(id, entrada.Versao,
            new Escopo(entrada.Servico, entrada.Centavos)))));

app.MapGet("/painel", (Painel painel) => painel.Ler());
app.MapPost("/painel/atualizacoes", (Painel painel) => new { novos = painel.Atualizar() });
app.Run();

static IResult Executar(Func<IResult> acao)
{
    try { return acao(); }
    catch (KeyNotFoundException) { return Results.NotFound(); }
    catch (MensagemInvalida) { return Results.BadRequest(); }
    catch (ArgumentException e) when (e.ParamName is "servico" or "centavos")
    {
        return Results.BadRequest();
    }
    catch (InvalidOperationException e) when (e is VersaoDivergente or
        ReferenciaIncompativel or ReparoJaLiberado or ConflitoDeGravacao)
    {
        return Results.Conflict();
    }
}

public sealed record Pedido(string Servico, int Centavos);
public sealed record Aceite(int Versao);
public sealed record Revisao(int Versao, string Servico, int Centavos);
public partial class Program;
