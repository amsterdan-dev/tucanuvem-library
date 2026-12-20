public sealed class Janela() : Etapa(29, "2,1", "1,2")
{
    public override string Sql => """
        create or replace view resumo as
          select carga,date_trunc('hour',instante,'UTC') hora,count(*) n,sum(decimos) soma
          from processado group by 1,2
        """;
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/horas/{carga}",async (string carga) => Results.Text(await db.Ler("""
            select coalesce(json_agg(r order by hora)::text,'[]') from resumo r where carga=$1
            """,carga),"application/json"));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        foreach(var (id,m) in new[]{("ja",840),("jb",risco?900:899),("jc",900)})
            await Diario.Gravar(db,Relogio.Marco(id,"T29",m,"via"));
        await Consumidor.Avancar(db,"T29");
        using var res=await mesa.Http.GetAsync("/horas/T29");
        res.EnsureSuccessStatusCode();
        Mesa.Exigir(res.Content.Headers.ContentType?.MediaType=="application/json","tipo do resumo");
        using var dados=await res.Content.ReadFromJsonAsync<JsonDocument>();
        var horas=dados!.RootElement;
        Mesa.Exigir(horas.GetArrayLength()==2,"duas horas");
        for(var i=0;i<2;i++)
        {
            var grupo=horas[i];
            var n= i==(risco ? 1 : 0) ? 2 : 1;
            Mesa.Exigir(grupo.GetProperty("hora").GetDateTimeOffset().UtcDateTime.Hour==14+i &&
                grupo.GetProperty("n").GetInt64()==n && grupo.GetProperty("soma").GetInt64()==45*n,
                "hora, contagem ou soma incorreta");
        }
        return await db.Ler("select string_agg(n::text,',' order by hora) from resumo where carga='T29'");
    }
}
