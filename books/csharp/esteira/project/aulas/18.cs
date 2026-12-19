static partial class Esteira
{
    sealed class Copia
    {
        public readonly byte[] Corpo = new byte[262144];
    }

    static readonly List<Copia> Historico = [];

    public static async Task Aula18(bool erro, string[] args)
    {
        long antes = GC.GetTotalMemory(true);
        for (int i = 0; i < 128; i++)
        {
            var pagina = new Copia();
            pagina.Corpo[0] = (byte)i;
            if (erro) Historico.Add(pagina);
        }
        long vivos = GC.GetTotalMemory(true) - antes;
        Console.WriteLine($"pid={Environment.ProcessId} cópias={Historico.Count} diferença={vivos}");
        if (args.Contains("plantao"))
        {
            for (int i = 0; i < 90; i++)
            {
                foreach (var linha in Gerar(5000, 511)) _ = Ler(linha);
                await Task.Delay(500);
            }
        }
        Exigir(vivos < 4 * 1024 * 1024 && Historico.Count == 0, "cópias vivas");
    }
}
