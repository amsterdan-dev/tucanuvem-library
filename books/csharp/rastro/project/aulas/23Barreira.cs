public sealed class Barreira() : Etapa(23, "novo", "velho")
{
    public override string Sql => """
        create table if not exists mandato(chave text primary key,epoca bigint not null,lider text not null)
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await db.Mudar("insert into mandato values('rota',8,'novo')");
        await db.Mudar("""
            update mandato set lider='velho',epoca=7 where chave='rota' and ($1 or epoca<7)
            """,risco);
        return await db.Ler("select lider from mandato where chave='rota'");
    }
}
