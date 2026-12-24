public class Postos
{
    [Fact]
    public void UmaListaPodeResgatarOutra()
    {
        string[] a = ["P75-C","P75-R"];
        string[] b = ["AZ-C","P75-R","P90-R"];
        var ambas = Comparar.Juntar(a,b);
        Assert.Equal("P75-R", ambas[0]);
        Assert.Equal(0.5, Comparar.Reciproca(b,"P75-R"));
        Assert.Equal(1, Comparar.Reciproca(ambas,"P75-R"));
        Assert.Equal(0, Comparar.Reciproca(ambas,"TONER"));
    }
}
