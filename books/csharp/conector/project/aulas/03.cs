static partial class Conector
{
    static async Task<(int Codigo, string Saida)> Executar(string comando, string url, string? motivo = null)
    {
        var inicio = new ProcessStartInfo(comando)
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false
        };
        if (comando == "node") inicio.ArgumentList.Add("/js/painel.js");
        inicio.ArgumentList.Add(url);
        using var processo = Process.Start(inicio)!;
        var saida = processo.StandardOutput.ReadToEndAsync();
        var detalhes = processo.StandardError.ReadToEndAsync();
        await processo.WaitForExitAsync();
        string primeira = (await detalhes).Split('\n')[0];
        if (processo.ExitCode != 0)
        {
            // O painel escreve a exceção depois do nome do arquivo.
            string resumo = comando == "node" && (await detalhes).Contains("Error: extrato inválido")
                ? "extrato inválido" : primeira;
            Console.WriteLine($"{comando} ({processo.ExitCode}): {resumo}");
        }
        if (motivo != null && (processo.ExitCode == 0 || !primeira.Contains(motivo)))
            throw new Exception("esperava recusa pelo nome do campo");
        return (processo.ExitCode, (await saida).Trim());
    }

    public static async Task Aula03(bool erro, string[] args)
    {
        await using var app = Servidor();
        VersaoUm(app, renomear: erro);
        using var http = await Cliente(app);
        var antigo = await Executar("caixa", app.Urls.Single(),
            erro ? "no value given for required property totalCentavos" : null);
        Console.WriteLine($"Go={antigo}");
        Exigir(antigo == (0, "BRL 790"), "cliente antigo quebrou");
    }
}
