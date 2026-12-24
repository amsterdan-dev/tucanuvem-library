public class Calendario
{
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
