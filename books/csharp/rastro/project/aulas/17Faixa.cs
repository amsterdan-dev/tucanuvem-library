public sealed class Faixa() : Etapa(17, "manha,tarde", "manha,manha")
{
    public override string Sql => """
        create table if not exists faixa(minuto int not null,id text not null)
            partition by range(minuto);
        create table if not exists manha partition of faixa for values from (0) to (720);
        create table if not exists tarde partition of faixa for values from (720) to (1440)
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await db.Mudar("insert into faixa values (719,'A'),($1,'B')",risco?719:720);
        return await db.Ler("""
            select string_agg(t.relname,',' order by f.id)
            from faixa f join pg_class t on t.oid=f.tableoid
            """);
    }
}
