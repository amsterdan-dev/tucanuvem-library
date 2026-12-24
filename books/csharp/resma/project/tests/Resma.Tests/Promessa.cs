public class Promessa
{
    [Theory]
    [InlineData("inventada")]
    [InlineData("aurora1")]
    [InlineData("mare1")]
    public void ForaDoConjunto(string id)
    {
        var f = Importador.Obter("Aurora","Centro",new(2027,3,10))!;
        Assert.Null(Citacao.Revisar(f, new("Entrega",id)).Usada);
        var falsa = Citacao.Revisar(f, new("Entrega garantida",f.Id));
        Assert.NotNull(falsa.Usada);
        Assert.Contains("Rever", falsa.Aviso);
    }
}
