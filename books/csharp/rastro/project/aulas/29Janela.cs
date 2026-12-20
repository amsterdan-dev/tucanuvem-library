public sealed class Janela() : Etapa(29, "2,1", "1,2")
{
    public override string Sql => """
        create or replace view resumo as
          select carga,date_trunc('hour',instante,'UTC') hora,count(*) n,sum(decimos) soma
          from processado group by 1,2
        """;
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/horas/{carga}",(string carga) => db.Ler("""
            select coalesce(json_agg(r order by hora)::text,'[]') from resumo r where carga=$1
            """,carga));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        foreach(var (id,m) in new[]{("ja",840),("jb",risco?900:899),("jc",900)})
            await Diario.Gravar(db,Relogio.Marco(id,"T29",m,"via"));
        await Consumidor.Avancar(db,"T29");
        return await db.Ler("select string_agg(n::text,',' order by hora) from resumo where carga='T29'");
    }
}
