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
}
