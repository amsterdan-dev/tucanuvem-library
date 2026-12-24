static partial class Razao
{
    const System.Data.IsolationLevel Isolamento = System.Data.IsolationLevel.RepeatableRead;

    public static async Task Aula15(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        await using (var corte = await db.BeginTransactionAsync(Isolamento))
        {
            long antes = await SaldoVale(db);
            var depois = await Pagar("tarde",100);
            long durante = await SaldoVale(db);
            await corte.CommitAsync();
            long agora = await SaldoVale(db);
            Console.WriteLine($"corte={antes},{durante} novo={agora}");
            Exigir(depois == Saida.Confirmada && antes == 1000 && durante == 1000 && agora == 900,
                "manter o mesmo corte enquanto uma venda é confirmada");
        }

        await Diario(db);
        var dupla = new Encontro();
        var vendas = await Task.WhenAll(Pagar("norte",700,dupla), Pagar("sul",700,dupla));
        Exigir(vendas.Contains(Saida.Confirmada) && vendas.Contains(Saida.SemSaldo), "conferir disputa");
        string id = vendas[0] == Saida.Confirmada ? "norte" : "sul";
        var retorno = await Recuperar("final",100,erro);
        await using var foto = await db.BeginTransactionAsync(Isolamento);
        var falhas = await Comparar(db, false, (id,700), ("final",100));
        var equilibrio = (bool)(await Valor(db, """
            select count(*)=3 and bool_and(n=2 and soma=0) from
              (select chave,count(*) n,sum(assinado) soma from pernas group by chave) pares
            """))!;
        long caixa = (long)(await Valor(db, "select sum(assinado)::bigint from pernas where conta=1"))!;
        long vale = await SaldoVale(db);
        long loja = (long)(await Valor(db, "select -sum(assinado)::bigint from pernas where conta=3"))!;
        long orfaos = await Orfaos(db);
        await foto.CommitAsync();
        Console.WriteLine($"venceu={id} retorno={retorno} caixa={caixa} vale={vale} barraca={loja} diferenças={falhas.Length}");
        Exigir(retorno == Saida.Repetida && equilibrio && falhas.Length == 0 && orfaos == 0 &&
            caixa == 1000 && vale == 200 && loja == 800 && caixa == vale + loja,
            "fechar sem perder nem duplicar a última venda");
    }
}
