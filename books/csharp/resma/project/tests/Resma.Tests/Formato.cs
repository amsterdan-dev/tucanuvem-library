public class Formato
{
    [Theory]
    [InlineData("{", "ilegível")]
    [InlineData("""{"Quantidade":2,"Unidade":"A4","Gramatura":75}""", "fora do domínio")]
    [InlineData("""{"Quantidade":10,"Unidade":"caixa","Gramatura":null}""", "conferir")]
    [InlineData("""{"Quantidade":1,"Unidade":"caixa","Gramatura":null}""", "conferir")]
    public async Task Cartoes(string json, string estado)
    {
        using var eco = new Eco(json);
        var s = await new LeitorDeMensagem(eco).Extrair("Uma caixa com dez resmas", TestContext.Current.CancellationToken);
        Assert.Equal(estado, s.Estado);
    }
}
