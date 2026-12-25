using System.Text.Json;

public class Conversa
{
    static async Task<JsonElement> Analisar(string[] mensagens, int gramas = 75, int conteudo = 10)
    {
        var item = new Palpite("papel", 2, "caixa", conteudo, gramas, "2 caixas");
        using var eco = new Eco(JsonSerializer.Serialize(new Conjunto([item], [])));
        var leitura = await new Separador(eco).Ler(mensagens, TestContext.Current.CancellationToken);
        return JsonSerializer.SerializeToElement(leitura);
    }

    [Fact]
    public async Task TrechoDaSegundaMensagem()
    {
        var leitura = await Analisar(["Bom dia.", "2 caixas de A4"]);
        var apoio = leitura.GetProperty("itens")[0].GetProperty("apoio");
        Assert.Equal(2, apoio.GetProperty("Mensagem").GetInt32());
        Assert.Equal(0, apoio.GetProperty("Inicio").GetInt32());
    }

    [Fact]
    public async Task RepeticaoEntreMensagens()
    {
        var leitura = await Analisar(["Foram 2 caixas.", "2 caixas de A4"]);
        var apoio = leitura.GetProperty("itens")[0].GetProperty("apoio");
        Assert.Equal(JsonValueKind.Null, apoio.GetProperty("Inicio").ValueKind);
        Assert.Equal(JsonValueKind.Null, apoio.GetProperty("Mensagem").ValueKind);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(75, -1)]
    public async Task MedidasImpossiveis(int gramas, int conteudo)
    {
        var leitura = await Analisar(["2 caixas de A4"], gramas, conteudo);
        Assert.True(leitura.TryGetProperty("aviso", out _));
        Assert.False(leitura.TryGetProperty("itens", out _));
    }
}
