public class Palavras
{
    [Fact]
    public void LeituraBruta()
    {
        Assert.Equal(new Leitura(2, "caixa", 75),
            PorRegras.Regra("Preciso de 2 caixas de papel A4 75 g."));
        Assert.Equal(6, PorRegras.ComDicionario("meia dúzia de resmas").Quantidade);
        var texto = "Na semana passada foram 9 caixas. Hoje quero 3 resmas de A4 75g.";
        Assert.NotEqual(new Leitura(3, "resma", 75), PorRegras.Regra(texto));
    }
}
