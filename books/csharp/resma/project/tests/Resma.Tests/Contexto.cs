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
        var mensagens = Assert.Single(eco.Chamadas);
        Assert.Collection(mensagens,
            m => Assert.Equal(Microsoft.Extensions.AI.ChatRole.System, m.Role),
            m => Assert.Equal(Microsoft.Extensions.AI.ChatRole.User, m.Role));
        using var json = System.Text.Json.JsonDocument.Parse(mensagens[1].Text);
        var fonte = Importador.Ler().Single(f => f.Id == "aurora2");
        Assert.Equal(fonte.Id, json.RootElement.GetProperty("Id").GetString());
        Assert.Equal(fonte.Texto, json.RootElement.GetProperty("Texto").GetString());
        Assert.All(mensagens, m => {
            Assert.DoesNotContain("mare1", m.Text);
            Assert.DoesNotContain("Retirada no balc", m.Text);
        });
    }
}
