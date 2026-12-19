static partial class Esteira
{
    static IEnumerable<string> Gerar(int quantidade, int largura = 0)
    {
        for (int i = 1; i <= quantidade; i++)
        {
            int preco = i % 997 == 0 ? -1 : 100 + i % 900;
            yield return $"{i};{preco};{i % 11}".PadRight(largura);
        }
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        if (args.Length == 1 && args[0] == "filho")
        {
            try
            {
                IEnumerable<string> linhas = Gerar(100_000, 511);
                if (erro) linhas = linhas.ToList();
                long bytes = 0;
                foreach (var linha in linhas) bytes += linha.Length + 1;
                Console.WriteLine($"bytes={bytes}");
            }
            catch (OutOfMemoryException)
            {
                Console.WriteLine("SEM_MEMORIA");
            }
            return;
        }

        var inicio = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true };
        inicio.ArgumentList.Add(typeof(Esteira).Assembly.Location);
        inicio.ArgumentList.Add(erro ? "erro" : "aula");
        inicio.ArgumentList.Add("filho");
        inicio.Environment["DOTNET_GCHeapHardLimit"] = "2000000";
        using var filho = Process.Start(inicio)!;
        var saida = await filho.StandardOutput.ReadToEndAsync();
        await filho.WaitForExitAsync();
        Console.Write(saida);
        if (filho.ExitCode != 0) throw new Exception("falha do processo");
        Exigir(!saida.Contains("SEM_MEMORIA"), "remessa retida");
        if (!saida.Contains("bytes=51200000")) throw new Exception("volume errado");
    }
}
