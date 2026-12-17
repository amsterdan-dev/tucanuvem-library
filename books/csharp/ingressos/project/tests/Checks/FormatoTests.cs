using Xunit;

public class FormatoTests
{
    private readonly Guid op = Guid.NewGuid();

    [Fact]
    public void Antiga()
    {
        var linha = new Linha(7, op, "reservada", 1, """{"assento":3}""");
        Assert.Equal(new Fato(7, op, 3, null), linha.Ler());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IdaEVolta(bool soltar)
    {
        var fato = new Fato(8, op, 4, soltar ? Guid.NewGuid() : null);
        var linha = Linha.Gravar(fato);
        Assert.Equal(2, linha.Formato);
        Assert.Equal(soltar ? "liberada" : "reservada", linha.Tipo);
        Assert.Equal(fato, linha.Ler());
    }

    [Fact]
    public void Desconhecido()
        => Assert.Throws<InvalidDataException>(() => new Linha(1, op, "reservada", 9, "{}").Ler());

    [Fact]
    public void CampoFaltando()
        => Assert.Throws<System.Text.Json.JsonException>(() =>
            new Linha(1, op, "reservada", 2, """{"lugar":3}""").Ler());

    [Fact]
    public void TipoTrocado()
        => Assert.Throws<InvalidDataException>(() =>
            new Linha(1, op, "liberada", 2, """{"lugar":3,"cancelada":null}""").Ler());
}
