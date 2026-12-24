using System.Diagnostics;
using Central;
using Xunit;

public class PerdaTests
{
    private static async Task<(int Codigo, string Texto)> Filho(string comando)
    {
        var inicio = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            ArgumentList = { typeof(Comandos).Assembly.Location, "volatil", comando }
        };
        var arquivo = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
        inicio.Environment["ArquivoAvisos"] = arquivo;
        using var processo = Process.Start(inicio)!;
        var ct = TestContext.Current.CancellationToken;
        var texto = await processo.StandardOutput.ReadToEndAsync(ct);
        await processo.WaitForExitAsync(ct);
        Assert.False(File.Exists(arquivo), "O comando volátil abriu o banco.");
        return (processo.ExitCode, texto.Trim());
    }

    [Fact]
    public async Task AceiteNaoSobreviveAoProcesso()
    {
        Assert.Equal((91, "aceito=True"), await Filho("cair"));
        Assert.Equal((0, "restantes=0"), await Filho("ler"));
    }

    [Fact]
    public async Task ComandoDesconhecidoFalha() =>
        Assert.Equal(2, (await Filho("estranho")).Codigo);
}
