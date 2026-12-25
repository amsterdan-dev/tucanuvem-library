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
    }

    [Theory]
    [InlineData("Entrega garantida antes das 12h.", true)]
    [InlineData("Entrega estimada.", true)]
    [InlineData("Entrega garantida.", true)]
    [InlineData("Estimativa de dois dias úteis. Corte às 12h.", false)]
    public void Condicoes(string frase, bool alerta)
    {
        var f = Importador.Obter("Aurora","Centro",new(2027,3,10))!;
        var resposta = Citacao.Revisar(f, new(frase,f.Id));
        Assert.Equal(frase, resposta.Usada?.Frase);
        Assert.Equal(alerta ? "Rever promessa ou corte." : "Conferir sentido com a fonte.",
            resposta.Aviso);
    }
}
