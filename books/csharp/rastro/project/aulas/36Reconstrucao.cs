public sealed class Reconstrucao() : Etapa(36, "0,0", "1,1")
{
    public static async Task Reconstruir(Banco db,string carga)
    {
        await using var c=await db.Abrir();
        await using var t=await c.BeginTransactionAsync();
        foreach(var sql in new[]{
            "delete from processado where carga=$1",
            "insert into processado select id,carga,instante,decimos from diario where carga=$1"})
        {
            await using var cmd=Banco.Comando(c,sql,carga);
            await cmd.ExecuteNonQueryAsync();
        }
        await t.CommitAsync();
    }
    public static Task<string> Diferencas(Banco db,string carga) => db.Ler("""
        with a as (select id,carga,instante,decimos from diario where carga=$1),
             b as (select id,carga,instante,decimos from processado where carga=$1)
        select (select count(*) from (table a except table b) x)
            ||','|| (select count(*) from (table b except table a) y)
        """,carga);

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("v36","T36",4,"rio",95));
        await Consumidor.Avancar(db,"T36");
        await db.Mudar("update processado set decimos=0 where id='v36'");
        if(!risco) await Reconstruir(db,"T36");
        return await Diferencas(db,"T36");
    }
}
