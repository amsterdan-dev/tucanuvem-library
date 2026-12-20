public sealed class Quarentena() : Etapa(23, "3,0", "2,1")
{
    public static async Task Tentar(Banco db, string id)
    {
        var corpo = await db.Ler("""
            select corpo::text from caixa where id=$1 and tentativas<3 and not entregue
            """,id);
        if (corpo == "-") return;
        try
        {
            if (Ponte.Ler(corpo) != null)
            {
                await Entrega.Enviar(db,id,false);
                return;
            }
        }
        catch (JsonException) { /* formato ilegível */ }
        await db.Mudar("""
            update caixa set tentativas=tentativas+1
            where id=$1 and tentativas<3 and not entregue
            """,id);
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await db.Mudar("insert into caixa(id,corpo) values ('veneno','{}')");
        await db.Mudar("""
            insert into caixa(id,corpo) values ('tipo','{"instante":[]}')
            """);
        await Tentar(db,"tipo");
        Mesa.Exigir(await db.Ler("select tentativas from caixa where id='tipo'")=="1","tipo incompatível");
        for (var i=0; i<(risco?2:6); i++) await Tentar(db,"veneno");
        return await db.Ler("""
            select tentativas || ',' || case when tentativas < 3 then 1 else 0 end
            from caixa where id='veneno'
            """);
    }
}
