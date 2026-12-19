static partial class Razao
{
    public static async Task Aula13(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        await Pagar("z",400);
        await Pagar("a",200);
        await Estornar("z","volta");
        var ordem = erro ? "chave" : "ordem";
        await using var cmd = Comando(db, $"""
            select chave,-assinado,
              sum(-assinado) over (order by {ordem} rows unbounded preceding)::bigint
            from pernas where conta=$1 order by {ordem}
            """, Vale);
        var serie = new List<long>();
        await using (var leitor = await cmd.ExecuteReaderAsync())
        {
            while (await leitor.ReadAsync())
            {
                serie.Add(leitor.GetInt64(2));
                Console.WriteLine($"{leitor.GetString(0)} {leitor.GetInt64(1)} -> {serie.Last()}");
            }
        }
        Exigir(serie.SequenceEqual([1000L,600L,400L,800L]) && serie.Last() == await SaldoVale(db),
            "reconstruir o saldo em ordem de lançamento");
    }
}
