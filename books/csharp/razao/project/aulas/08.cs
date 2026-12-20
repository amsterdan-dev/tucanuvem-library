static partial class Razao
{
    enum Saida { Confirmada, Repetida, Conflito, SemSaldo }
    sealed class Encontro
    {
        int chegaram;
        readonly TaskCompletionSource liberar = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task Aguardar()
        {
            if (Interlocked.Increment(ref chegaram) == 2) liberar.TrySetResult();
            await liberar.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
    }

    static async Task<Saida> Pagar(string chave, long valor, Encontro? dupla = null, bool livre = false)
    {
        if (valor <= 0 || string.IsNullOrWhiteSpace(chave)) throw new ArgumentException();
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        if (!livre)
        {
            if (dupla != null) await dupla.Aguardar();
            await Valor(db, "select id from conta where id=2 for update");
        }
        if (await Recibo(db, chave, valor) == 0)
        {
            var anterior = await Valor(db, """
                select valor from movimento where chave=$1 and debito=2 and credito=3
                """, chave);
            return anterior is long v && v == valor ? Saida.Repetida : Saida.Conflito;
        }
        var saldo = await SaldoVale(db);
        if (livre && dupla != null) await dupla.Aguardar();
        if (saldo < valor) return Saida.SemSaldo;
        await Compra(db, chave, valor);
        await tx.CommitAsync();
        return Saida.Confirmada;
    }

    public static async Task Aula08(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        var limite = new Encontro();
        var exatas = await Task.WhenAll(Pagar("pao",700,limite), Pagar("suco",300,limite));
        var extra = await Pagar("doce",1);
        Exigir(exatas.All(x => x == Saida.Confirmada) && extra == Saida.SemSaldo &&
            await SaldoVale(db) == 0 && await Orfaos(db) == 0, "poder gastar o último centavo");
        Console.WriteLine("700 + 300 aceitos, mais 1 recusado");

        await Diario(db);
        var dupla = new Encontro();
        var r = await Task.WhenAll(Pagar("a",700,dupla,erro), Pagar("b",700,dupla,erro));
        long saldo = await SaldoVale(db);
        Console.WriteLine($"a={r[0]} b={r[1]} vale={saldo}");
        Exigir(r.Count(x => x == Saida.Confirmada) == 1 && r.Contains(Saida.SemSaldo)
            && saldo == 300 && await Orfaos(db) == 0, "impedir o segundo gasto sem saldo");
    }
}
