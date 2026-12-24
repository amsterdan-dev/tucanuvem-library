public class Contratos
{
    [Theory]
    [InlineData("Aurora", "Ipê", 9000)]
    [InlineData("Aurora", "Cedro", 9600)]
    [InlineData("Maré", "Sol", 14100)]
    [InlineData("Maré", "Ipê", null)]
    public void MesmoCodigo(string empresa, string comprador, int? total)
    {
        var p = new Pedido(comprador, ["3 resmas"], [new(1, "P75-R", 3)]);
        Assert.Equal(total, Precos.Cotar(empresa, p, 1)?.Total);
    }

    [Fact]
    public void Vigencia()
    {
        Assert.Equal(1, Precos.Versao(Precos.Troca.AddTicks(-1)));
        Assert.Equal(2, Precos.Versao(Precos.Troca));
    }
}
