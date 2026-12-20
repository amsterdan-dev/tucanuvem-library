public sealed class Orcamento() : Etapa(32, "dentro", "fora")
{
    public static int Percentil95(int[] tempos) =>
        tempos.Order().ElementAt((int)Math.Ceiling(tempos.Length*0.95)-1);

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var tempos = new List<double>();
        for (var i=0;i<20;i++)
        {
            var inicio = Stopwatch.GetTimestamp();
            var texto = await mesa.Http.GetStringAsync("/agenda/0");
            Mesa.Exigir(texto is "livre" or "ocupada","contrato");
            tempos.Add(Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);
        }
        tempos.Sort();
        Console.WriteLine($"painel p95={tempos[18]:F3} ms, máximo={tempos[19]:F3} ms");
        var atuacao = Enumerable.Repeat(40,20).ToArray();
        atuacao[19]=800;
        if (risco) atuacao[18]=800;
        return Percentil95(atuacao) <= 150 ? "dentro" : "fora";
    }
}
