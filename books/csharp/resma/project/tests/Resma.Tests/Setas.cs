public class Setas
{
    [Fact]
    public void Direcao()
    {
        Assert.Equal(0, Vetorizador.Distancia([1,0], [2,0]));
        Assert.Equal(1, Vetorizador.Distancia([1,0], [0,1]));
        Assert.Throws<ArgumentException>(() => Vetorizador.Distancia([0,0], [0,1]));
    }
}
