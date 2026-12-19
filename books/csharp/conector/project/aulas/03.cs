static partial class Conector
{
    static async Task<(int Codigo, string Saida)> Executar(string comando, string url)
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
        if (processo.ExitCode != 0) Console.WriteLine((await detalhes).Split('\n')[0]);
        return (processo.ExitCode, (await saida).Trim());
    }

    public static async Task Aula03(bool erro, string[] args)
    {
        await using var app = Servidor();
        VersaoUm(app, renomear: erro);
        using var http = await Cliente(app);
        var antigo = await Executar("caixa", app.Urls.Single());
        Console.WriteLine($"Go={antigo}");
        Exigir(antigo == (0, "BRL 790"), "cliente antigo quebrou");
    }
}
