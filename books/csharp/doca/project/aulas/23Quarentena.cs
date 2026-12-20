public sealed class Quarentena() : Etapa(23, "3,0", "2,1")
{
    public static async Task Tentar(Banco db, string id)
    {
        try
        {
            await Entrega.Enviar(db,id,false);
            return;
        }
        catch (JsonException) { /* tipo ilegível */ }
        catch (InvalidDataException) { /* corpo ou identidade incompatível */ }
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
        await db.Mudar("""
            insert into caixa(id,corpo) values
            ('outra','{"tipo":"saida.v1","id":"erro","carga":"A","instante":"2026-12-20T03:00:00Z"}'),
            ('colisao','{"tipo":"saida.v1","id":"colisao","carga":"A","instante":"2026-12-20T03:00:00Z"}');
            insert into destino values ('colisao','B','2026-12-20T03:00:00Z')
            """);
        await Tentar(db,"outra");
        await Tentar(db,"colisao");
        Mesa.Exigir(await db.Ler("""
            select count(*) from caixa where id in ('outra','colisao')
            and not entregue and tentativas=1
            """)=="2","confirmação indevida de identidade");
        Mesa.Exigir(await db.Ler("select count(*) from destino where id='erro'")=="0",
            "efeito da ficha trocada");
        for (var i=0; i<(risco?2:6); i++) await Tentar(db,"veneno");
        return await db.Ler("""
            select tentativas || ',' || case when tentativas < 3 then 1 else 0 end
            from caixa where id='veneno'
            """);
    }
}
