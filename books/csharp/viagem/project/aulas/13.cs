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
            if (await Estado("central", args[0]) != "cobrar") return;
            string chave = args.Length == 2 && args[1] == "trocar" ? "V8" : args[0];
            await Iniciar("caixa", chave, "pago");
            if (await Estado("caixa", chave) == "pago")
                await Mudar("central", chave, "cobrar", "embarcar");
            return;
        }
        await Preparar();
        int queda = await Processo("primeiro");
        if (queda != 23 || await Estado("central", "V7") != "cobrar" ||
            await Estado("caixa", "V7") != "pago")
            throw new Exception("queda fora da janela");
        if (await Processo("V8") != 0 || await Estado("caixa","V8") != "ausente")
            throw new Exception("pagamento sem viagem");
        int novo = await Processo("V7", erro ? "trocar" : "retomar");
        await Iniciar("central", "V9", "cobrar");
        await Iniciar("caixa", "V9", "estornado");
        if (await Processo("V9") != 0 || await Estado("central", "V9") != "cobrar" ||
            await Estado("caixa", "V9") != "estornado") throw new Exception("embarque sem pagamento");
        var fase = await Estado("central", "V7");
        Console.WriteLine($"saídas={queda}/{novo} retomada={fase}");
        if (novo != 0 || await Estado("caixa","V7") != "pago" ||
            (erro && (fase != "cobrar" || await Estado("caixa","V8") != "pago")))
            throw new Exception("controle da retomada");
        Exigir(fase == "embarcar" && await Estado("caixa", "V8") == "ausente",
               "recomeço do zero");
    }
}
