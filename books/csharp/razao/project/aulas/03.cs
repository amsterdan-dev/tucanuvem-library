static partial class Razao
{
    static long[] Dividir(long total, int partes, bool perder)
    {
        if (total < 0 || partes is < 1 or > 1000) throw new ArgumentOutOfRangeException();
        var (baseInteira, resto) = long.DivRem(total, partes);
        return Enumerable.Range(0, partes)
            .Select(i => baseInteira + (!perder && i < resto ? 1 : 0)).ToArray();
    }

    public static Task Aula03(bool erro, string[] args)
    {
        var cotas = Dividir(1000, 3, erro);
        Console.WriteLine(string.Join(" + ", cotas));
        Exigir(cotas.SequenceEqual([334L,333L,333L]) && cotas.Sum() == 1000 &&
            Dividir(2, 3, false).SequenceEqual([1L,1L,0L]), "distribuir o resto uma vez");
        foreach (var (valor, pessoas) in new[] { (-1L, 1), (1L, 0), (1L, 1001) })
        {
            try { Dividir(valor, pessoas, false); }
            catch (ArgumentOutOfRangeException) { continue; }
            Exigir(false, "recusar total negativo ou quantidade fora do limite");
        }
        int casos = 0;
        foreach (int n in new[] { 1, 2, 3, 7, 10, 99, 1000 })
        foreach (long t in new[] { 0L, 1L, n - 1L, n, n + 1L, 10_001L, long.MaxValue }.Distinct())
        {
            var partes = Dividir(t, n, false);
            Int128 soma = 0;
            foreach (long valor in partes) soma += valor;
            Exigir(partes.Length == n && soma == t && partes.Min() >= 0 &&
                partes.Max() - partes.Min() <= 1 && partes.SequenceEqual(partes.OrderDescending()),
                $"conservar a soma, a ordem e a distância máxima de um centavo (total={t}, pessoas={n})");
            casos++;
        }
        Console.WriteLine($"distribuições verificadas={casos}");
        return Task.CompletedTask;
    }
}
