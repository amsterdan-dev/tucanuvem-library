using Microsoft.AspNetCore.Http;

public class Demora
{
    [Fact]
    public async Task Limite()
    {
        using var eco = new Eco("{}", 30000);
        var r = await Espera.Tentar(async t =>
        {
            await new Separador(eco).Ler(["teste"], t);
            return Results.Ok();
        }, TestContext.Current.CancellationToken, 100);
        Assert.Equal(503, ((IStatusCodeHttpResult)r).StatusCode);
        Assert.Equal("tempo", Motivo(r));
        Assert.Single(eco.Entradas);
        Assert.True(eco.Cancelado);
        var terceiro = new CancellationToken(canceled: true);
        var interrompida = await Espera.Tentar(_ => Task.FromCanceled<IResult>(terceiro),
            TestContext.Current.CancellationToken);
        Assert.Equal(503, ((IStatusCodeHttpResult)interrompida).StatusCode);
        Assert.Equal("interrompida", Motivo(interrompida));
        using var pedido = new CancellationTokenSource();
        pedido.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Espera.Tentar(t => Task.FromCanceled<IResult>(t), pedido.Token));
    }

    static string? Motivo(IResult r) =>
        System.Text.Json.JsonSerializer.SerializeToElement(((IValueHttpResult)r).Value)
            .GetProperty("motivo").GetString();

    [Fact]
    public async Task Vetores()
    {
        var ct = TestContext.Current.CancellationToken;
        var tags = System.Text.Json.JsonSerializer.SerializeToElement(
            new { models = new[] { new { name = Vetorizador.Modelo, digest = "outro" } } });
        var r = await Espera.Tentar(_ => { Indice.Conferir(tags); return Task.FromResult(Results.Ok()); }, ct);
        Assert.Equal(503, ((IStatusCodeHttpResult)r).StatusCode);
        Assert.Equal("gerador", Motivo(r));
        float[] v = new float[1024];
        Assert.Throws<GeradorInvalido>(() => Indice.Vetor([]));
        Assert.Throws<GeradorInvalido>(() => Indice.Vetor([[1]]));
        Assert.Throws<GeradorInvalido>(() => Indice.Vetor([v]));
        v[0] = float.NaN;
        Assert.Throws<GeradorInvalido>(() => Indice.Vetor([v]));
        v[0] = 1;
        Assert.Throws<GeradorInvalido>(() => Indice.Vetor([v,v]));
        Assert.Same(v, Indice.Vetor([v]));
    }
}
