using Dominio;
using Infra;
using Xunit;

public class FormatoTests
{
    [Theory]
    [InlineData(1, "0,01")]
    [InlineData(100, "1,00")]
    [InlineData(101, "1,01")]
    public void PreservaDuasCasas(int valor, string esperado)
    {
        var texto = new DecimalBrasileiro().Formatar(new Lancamento(41, valor));
        Assert.Equal($"Despesa 41 | R$ {esperado}", texto);
    }

    [Fact]
    public async Task HostEscolheuNovoFormato()
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        var ct = TestContext.Current.CancellationToken;
        using var r = await http.PostAsync("/despesas/41/reembolsos", null, ct);
        r.EnsureSuccessStatusCode();
        var texto = await http.GetStringAsync("/meus-reembolsos/41/comprovante", ct);
        Assert.Equal("Despesa 41 | R$ 42,80", texto);
    }
}
