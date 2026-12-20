public static class ProcessoPreco
{
    [System.Runtime.CompilerServices.ModuleInitializer]
    public static void Iniciar()
    {
        var args = Environment.GetCommandLineArgs();
        if (args.Length != 3 || args[1] != "preco") return;
        if (args[2] == "aguardar") Thread.Sleep(15000);
        Console.WriteLine(new BlocoIniciado().Centavos(int.Parse(args[2])));
        Environment.Exit(0);
    }
}

public sealed class Servico() : Etapa(24, "1250", "indisponível")
{
    public static async Task<int?> Consultar(int minutos, bool parar = false)
    {
        using var p = new Process();
        p.StartInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute=false, RedirectStandardOutput=true,
            ArgumentList={ "bin/Debug/net10.0/Terminal.dll","preco", parar ? "aguardar" : minutos.ToString() }
        };
        p.StartInfo.Environment.Remove("PG");
        p.Start();
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        try
        {
            if (parar) p.Kill();
            var linha = await p.StandardOutput.ReadLineAsync(prazo.Token);
            await p.WaitForExitAsync(prazo.Token);
            return p.ExitCode == 0 && int.TryParse(linha,out var centavos) ? centavos : null;
        }
        catch (OperationCanceledException)
        {
            if (!p.HasExited) p.Kill();
            await p.WaitForExitAsync();
            return null;
        }
    }

    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/simular/{minutos:int:range(0,1440)}",async Task<IResult> (int minutos) =>
            await Consultar(minutos) is int valor ? Results.Ok(valor) : Results.StatusCode(503));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var valor = await Consultar(31,risco);
        return valor?.ToString() ?? "indisponível";
    }
}
