public class Trechos
{
    [Fact]
    public void DezExiste()
    {
        const string t = "Uma caixa com dez resmas";
        var a = Apoio.Localizar(1, "quantidade", t, "dez resmas");
        Assert.Equal(14, a.Inicio);
        Assert.Equal("possível conteúdo", a.Papel);
        Assert.Null(Apoio.Localizar(1, "unidade", t, "dez caixas").Inicio);
        Assert.Null(Apoio.Localizar(2, "quantidade", "2 caixas ou 2 resmas", "2").Inicio);
    }
}
