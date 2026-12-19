static partial class Esteira
{
    static async Task<bool[]> Conferir(Oferta[] lote, CancellationToken token,
                                        bool truncar = false)
    {
        const int bloco = 128;
        var classificadas = new bool[lote.Length];
        int partes = (lote.Length + (truncar ? 0 : bloco - 1)) / bloco;
        var opcoes = new ParallelOptions { MaxDegreeOfParallelism = 2, CancellationToken = token };
        await Parallel.ForEachAsync(Enumerable.Range(0, partes), opcoes, (parte, parar) =>
        {
            parar.ThrowIfCancellationRequested();
            int fim = Math.Min((parte + 1) * bloco, lote.Length);
            for (int i = parte * bloco; i < fim; i++) classificadas[i] = lote[i].Valida;
            return ValueTask.CompletedTask;
        });
        return classificadas;
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        foreach (int n in new[] { 0, 128, 1025 })
        {
            var ofertas = Gerar(n).Select(l => Ler(l)).ToArray();
            var estados = await Conferir(ofertas, default, erro);
            Console.WriteLine($"linhas={n} aceitas={estados.Count(x => x)}");
            Exigir(estados.SequenceEqual(ofertas.Select(x => x.Valida)), "cauda perdida");
        }
    }
}
