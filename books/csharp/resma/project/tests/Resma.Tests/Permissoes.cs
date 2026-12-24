public class Permissoes
{
    [Fact]
    public void UmaSo()
    {
        var f = new Ferramenta(Precos.Lista("Maré","Sol",1), Precos.Troca);
        Assert.Null(f.Executar("aprovar","P75-R"));
        Assert.Null(f.Executar("saldo","AZ-C"));
        Assert.Equal(0, f.Consultas);
        Assert.Equal(6, f.Executar("saldo","P75-R")?.Saldo);
        Assert.Null(f.Executar("saldo","P75-R"));
        Assert.Equal(1, f.Consultas);
    }
}
