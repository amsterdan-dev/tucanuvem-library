static partial class Viagem
{
    static async Task<int> Processo(params string[] argumentos)
    {
        var info = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        info.ArgumentList.Add(typeof(Viagem).Assembly.Location);
        info.ArgumentList.Add("aula");
        foreach (string a in argumentos) info.ArgumentList.Add(a);
        using var p = Process.Start(info) ?? throw new Exception("sem processo");
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try { await p.WaitForExitAsync(prazo.Token); }
        catch (OperationCanceledException) { p.Kill(true); throw; }
        return p.ExitCode;
    }

    public static async Task Aula13(bool erro, string[] args)
    {
        if (args.Length > 0)
        {
            if (args[0] == "primeiro")
            {
                await Iniciar("central", "V7", "cobrar");
                await Iniciar("caixa", "V7", "pago");
                Environment.Exit(23);
            }
            await Iniciar("caixa", args[0], "pago");
            await Mudar("central", args[0], "cobrar", "embarcar");
            return;
        }
        await Preparar();
        int queda = await Processo("primeiro");
        int novo = await Processo(erro ? "V8" : "V7");
        var fase = await Estado("central", "V7");
        Console.WriteLine($"saídas={queda}/{novo} retomada={fase}");
        Exigir(queda == 23 && novo == 0 && fase == "embarcar" &&
               await Estado("caixa", "V7") == "pago" && await Estado("caixa", "V8") == "ausente",
               "recomeço do zero");
    }
}
