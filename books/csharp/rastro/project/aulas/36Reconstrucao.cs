public sealed class Reconstrucao() : Etapa(36, "0,0", "1,1")
{
    public static async Task Reconstruir(Banco db,string carga)
    {
        await using var c=await db.Abrir();
        await using var t=await c.BeginTransactionAsync();
        await using var trava=Banco.Comando(c,"""
            lock table diario,pendente,processado in share row exclusive mode nowait
            """);
        await trava.ExecuteNonQueryAsync();
        await using var verificar=Banco.Comando(c,"""
            select case
              when exists (
                select from processado p where p.carga=$1 and not exists (
                  select from diario d where d.id=p.id and d.carga=p.carga))
                then 'fonte incompleta'
              when exists (select from pendente join diario using(id) where carga=$1)
                then 'lote pendente'
              else 'pronto' end
            """,carga);
        var estado=(string?)await verificar.ExecuteScalarAsync();
        if(estado!="pronto") throw new InvalidOperationException(estado);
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
        Mesa.Exigir(await Diario.Gravar(db,Relogio.Marco("v36","T36",4,"rio",95))==201,
            "faltou a medição de controle");
        try
        {
            await Reconstruir(db,"T36");
            throw new InvalidOperationException("reparo aceitou lote pendente");
        }
        catch (InvalidOperationException e) when (e.Message=="lote pendente") { }
        Mesa.Exigir(await Consumidor.Avancar(db,"T36")==1,"faltou consumir o lote");
        Mesa.Exigir(await Diferencas(db,"T36")=="0,0","controle antes do defeito");
        Task<string> Painel() => mesa.Http.GetStringAsync("/alertas/T36");
        Mesa.Exigir(await Painel()=="alarme","alarme inicial");
        await db.Mudar("update processado set decimos=0 where id='v36'");
        Mesa.Exigir(await Diferencas(db,"T36")=="1,1","faltou alterar a projeção");
        Mesa.Exigir(await Painel()=="normal","o defeito deveria ocultar o alarme");
        if(!risco) await Reconstruir(db,"T36");
        var fim=await Painel();
        Console.WriteLine($"painel: alarme -> normal -> {fim}");
        Mesa.Exigir(fim==(risco?"normal":"alarme"),"painel após o reparo");
        return await Diferencas(db,"T36");
    }
}
