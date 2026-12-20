public sealed class Disparador() : Etapa(22, "B", "-")
{
    public const string Proxima = """
        select id from caixa where id like 'fila%' and not entregue
        order by id limit 1 for update skip locked
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await db.Mudar("insert into caixa(id,corpo) values ('filaA','{}'),('filaB','{}')");
        await using var c = await db.Abrir();
        await using var t = await c.BeginTransactionAsync();
        await using var cmd = Banco.Comando(c,Proxima);
        Mesa.Exigir((string?)await cmd.ExecuteScalarAsync()=="filaA","primeiro");
        if (risco) await db.Mudar("update caixa set entregue=true where id='filaB'");
        return (await db.Ler(Proxima)).Replace("fila","");
    }
}
