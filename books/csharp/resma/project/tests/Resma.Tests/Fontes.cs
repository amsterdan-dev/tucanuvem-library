public class Fontes
{
    [Fact]
    public void MeiaNoite()
    {
        DateOnly marco = new(2027,3,1);
        Assert.Equal("aurora1", Importador.Obter("Aurora","Centro",marco.AddDays(-1))?.Id);
        var atual = Importador.Obter("Aurora","Centro",marco)!;
        Assert.Equal("aurora2", atual.Id);
        Assert.Contains("12h", atual.Texto);
        Assert.Equal(Importador.Ler(), Importador.Ler());
        Assert.Null(Importador.Obter("Aurora","Norte",marco));
    }
}
