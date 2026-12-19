static partial class Razao
{
    static long[] Dividir(long total, int partes, bool perder)
    {
        if (total < 0 || partes is < 1 or > 1000) throw new ArgumentOutOfRangeException();
        var baseInteira = Math.DivRem(total, partes, out long resto);
        return Enumerable.Range(0, partes)
            .Select(i => baseInteira + (!perder && i < resto ? 1 : 0)).ToArray();
    }

    public static Task Aula03(bool erro, string[] args)
    {
        var cotas = Dividir(1000, 3, erro);
        Console.WriteLine(string.Join(" + ", cotas));
        Exigir(cotas.SequenceEqual([334L,333L,333L]) && cotas.Sum() == 1000 &&
            Dividir(2, 3, false).SequenceEqual([1L,1L,0L]), "distribuir o resto uma vez");
        return Task.CompletedTask;
    }
}
