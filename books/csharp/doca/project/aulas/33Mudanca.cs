public sealed class Mudanca() : Etapa(33, "2,2", "2,1")
{
    public override string Sql => """
        create table if not exists legado(id int primary key, empresa text not null);
        alter table legado add column if not exists transportadora text
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await db.Mudar("insert into legado values(1,'Lua'),(2,'Sol') on conflict do nothing");
        await db.Mudar("""
            update legado set transportadora=empresa
            where id in (select id from legado where transportadora is null order by id limit $1)
            """,risco ? 1 : 2);
        return await db.Ler("""
            select count(empresa) || ',' || count(transportadora) from legado
            where empresa=coalesce(transportadora,empresa)
            """);
    }
}
