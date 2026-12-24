using Microsoft.AspNetCore.Http;

public class Demora
{
    [Fact]
    public async Task Limite()
    {
        using var eco = new Eco("{}", 30000);
        var r = await Espera.Tentar(async t =>
        {
            await new Separador(eco).Ler("teste", t);
            return Results.Ok();
        }, TestContext.Current.CancellationToken, 100);
        Assert.Equal(503, ((IStatusCodeHttpResult)r).StatusCode);
        Assert.Single(eco.Entradas);
    }
}
