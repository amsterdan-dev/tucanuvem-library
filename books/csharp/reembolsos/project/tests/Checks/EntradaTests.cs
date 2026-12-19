using Infra;
using Lote;
using Xunit;

public class EntradaTests
{
    [Theory]
    [InlineData("lia", 0, "1 41 Registrado")]
    [InlineData("rui", 3, "1 41 Proibido")]
    [InlineData("ana", 2, "Informe lia ou rui")]
    public void InformaResultadoPorLinha(string quem, int codigo, string trecho)
    {
        var caminho = Path.GetTempFileName();
        try
        {
            File.WriteAllText(caminho, """{"despesa":41}""");
            using var saida = new StringWriter();
            var rc = Entrada.Rodar([quem, caminho], () => new Memoria(), saida);
            Assert.Equal(codigo, rc);
            Assert.Contains(trecho, saida.ToString());
        }
        finally { File.Delete(caminho); }
    }

    [Fact]
    public void ArquivoAusenteNaoAbreRegistro()
    {
        var caminho = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Assert.Equal(4, Entrada.Rodar(["lia", caminho],
            () => throw new InvalidOperationException(), TextWriter.Null));
    }

    [Fact]
    public void FaltaCaminho() =>
        Assert.Equal(2, Entrada.Rodar(["lia"], () => new Memoria(), TextWriter.Null));

    [Fact]
    public void CaminhoVazioNaoAbreRegistro()
    {
        using var saida = new StringWriter();
        var rc = Entrada.Rodar(["lia", ""],
            () => throw new InvalidOperationException(), saida);
        Assert.Equal(2, rc);
        Assert.Contains("Informe lia ou rui", saida.ToString());
    }
}
