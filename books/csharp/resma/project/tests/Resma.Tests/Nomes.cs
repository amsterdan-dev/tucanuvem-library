public class Nomes
{
    [Fact]
    public void Apelido()
    {
        var lista = BuscaTextual.Elegiveis("Aurora", "Ipê", 1, 75, "resma");
        Assert.Equal("P75-R", Assert.Single(BuscaTextual.Buscar(lista, "SULFITE")));
        Assert.Empty(BuscaTextual.Buscar(lista, "P90-R"));
        Assert.Empty(BuscaTextual.Buscar(lista, "toner"));
    }
}
