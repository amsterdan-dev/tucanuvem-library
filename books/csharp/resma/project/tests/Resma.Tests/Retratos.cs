public class Retratos
{
    [Fact]
    public void SoMudouATabela()
    {
        var f = Ficha.Nova("Aurora", 7, new("Ipê", ["Papel e canetas"],
            [new(1,"P75-R",3), new(2,"AZ-C",2)], "Centro", true));
        Assert.Equal(13800, Revisar.Montar(f, Precos.Troca.AddMinutes(-1))?.Conta.Total);
        Assert.Equal(14100, Revisar.Montar(f, Precos.Troca)?.Conta.Total);
        Assert.Equal(1, f.Revisao);
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(10, false)]
    public void SaldoSomado(int mais, bool cabe)
    {
        var f = Ficha.Nova("Aurora", 8, new("Ipê", ["Papel"],
            [new(1,"P75-R",10),new(2,"P75-R",mais)], "Centro", true));
        Assert.Equal(cabe, Revisar.Montar(f, Precos.Troca) != null);
    }
}
