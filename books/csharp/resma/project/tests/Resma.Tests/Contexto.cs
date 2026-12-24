public class Contexto
{
    [Fact]
    public async Task Recuperar()
    {
        using var eco = new Eco("""{"Frase":"Dois dias","FonteId":"aurora2"}""");
        var r = new Responder(eco);
        var ct = TestContext.Current.CancellationToken;
        DateOnly dia = new(2027,3,10);
        Assert.Null((await r.Entrega("Aurora", null, dia, ct)).Usada);
        Assert.Empty(eco.Entradas);
        var c = await r.Entrega("Aurora", "Centro", dia, ct);
        Assert.Equal("aurora2", c.Disponivel?.Id);
        Assert.DoesNotContain("mare1", Assert.Single(eco.Entradas));
    }
}
