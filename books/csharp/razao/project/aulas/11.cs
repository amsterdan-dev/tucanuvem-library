static partial class Razao
{
    static async Task<bool> Estornar(string original, string chave)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(original);
        ArgumentException.ThrowIfNullOrWhiteSpace(chave);
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Valor(db, "select id from conta where id=2 for update");
        if (await Valor(db, """
            select valor from movimento
            where chave=$1 and debito=2 and credito=3 and estorna is null
            """, original) is not long valor) return false;
        if (await Recibo(db, chave, valor) == 0) return false;
        var n = await Alterar(db, """
            insert into movimento(chave,debito,credito,valor,estorna)
            select $1,credito,debito,valor,chave from movimento where chave=$2
            on conflict(estorna) do nothing
            """, chave, original);
        if (n == 0) return false;
        await tx.CommitAsync();
        return true;
    }

    public static async Task Aula11(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        await Pagar("torta",400);
        var corridas = await Task.WhenAll(Estornar("torta","a"), Estornar("torta","b"));
        string ganhou = corridas[0] ? "a" : "b";
        bool repetiu = await Estornar("torta", ganhou);
        bool semVenda = await Estornar("ausente","c");
        var prova = (bool)(await Valor(db, """
            select count(*)=1 and bool_and(chave=$1 and debito=3 and credito=2 and valor=400)
            from movimento where estorna='torta'
            """, ganhou))!;
        Exigir(corridas.Count(x => x) == 1 && !repetiu && !semVenda && prova &&
            await SaldoVale(db) == 1000 && await Orfaos(db) == 0, "localizar a devolução confirmada");
        Console.WriteLine($"devolução da torta localizada pela chave {ganhou}");

        await Diario(db);
        await Pagar("bolo",400);
        foreach (var (origem, nova) in new[] { ("bolo", ""), ("bolo", " "), (" ", "teste") })
        {
            bool invalida = false;
            try { await Estornar(origem, nova); }
            catch (ArgumentException) { invalida = true; }
            Exigir(invalida && await SaldoVale(db) == 600 && await Orfaos(db) == 0,
                "recusar identificadores em branco antes de estornar");
        }
        bool primeiro = await Estornar("bolo","volta");
        bool segundo = await Estornar("bolo","outra");
        Exigir(await Pagar("volta",400) == Saida.Conflito, "distinguir a devolução de uma compra");
        if (erro) await Alterar(db, "delete from movimento where chave in ('bolo','volta')");
        long linhas = (long)(await Valor(db, "select count(*) from movimento"))!;
        Console.WriteLine($"saldo={await SaldoVale(db)} registros={linhas} segundo={segundo}");
        Exigir(primeiro && !segundo && linhas == 3 && await Orfaos(db) == 0 &&
            await SaldoVale(db) == 1000, "guardar a compra e uma única inversão");
    }
}
