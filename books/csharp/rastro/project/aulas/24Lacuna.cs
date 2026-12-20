public sealed class Lacuna() : Etapa(24, "2,1", "2,0")
{
    public override string Sql => """
        create table if not exists correio(
            seq bigint generated always as identity primary key,
            texto text not null, visto boolean not null default false)
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await using var c=await db.Abrir();
        await using var t=await c.BeginTransactionAsync();
        await using var cmd=Banco.Comando(c,"insert into correio(texto) values('A')");
        await cmd.ExecuteNonQueryAsync();
        await db.Mudar("insert into correio(texto) values('B')");
        var ultimo=long.Parse(await db.Ler("select max(seq) from correio"));
        await db.Mudar("update correio set visto=true where texto='B'");
        await t.CommitAsync();
        var n=risco?await db.Ler("select count(*) from correio where seq>$1",ultimo)
            :await db.Ler("select count(*) from correio where not visto");
        return $"{ultimo},{n}";
    }
}
