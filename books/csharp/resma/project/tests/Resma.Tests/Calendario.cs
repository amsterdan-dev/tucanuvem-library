public class Calendario
{
    [Fact]
    public void SabadoAntesDoCorte()
    {
        var sabado = new DateTimeOffset(2026,12,26,11,0,0,TimeSpan.FromHours(-3));
        var prazo = Prazo.Calcular("Aurora","Centro",sabado);
        Assert.NotNull(prazo);
        Assert.Equal("aurora1", prazo.Fonte);
        Assert.Equal(new DateOnly(2026,12,28), prazo.Entrada);
        Assert.Equal(new DateOnly(2026,12,29), prazo.Entrega);
    }

    [Theory]
    [InlineData(11,59,12)]
    [InlineData(12,0,15)]
    public void Corte(int hora, int minuto, int dia)
    {
        var t = new DateTimeOffset(2027,3,10,hora,minuto,0,TimeSpan.FromHours(-3));
        Assert.Equal(new DateOnly(2027,3,dia), Prazo.Calcular("Aurora","Centro",t)?.Entrega);
        Assert.Null(Prazo.Calcular("Aurora",null,t));
        Assert.Null(Prazo.Calcular("Maré","Centro",t));
    }
}
