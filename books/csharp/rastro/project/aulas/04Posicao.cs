public sealed class Posicao() : Etapa(4, "estrada,3", "fila,3")
{
    public override string Sql => """
        create or replace view atual as
        select distinct on(carga) carga,id,ponto,instante,decimos from diario
        order by carga,instante desc,id collate "C" desc
        """;
    public static Task<string> Atual(Banco db,string carga) =>
        db.Ler("select ponto from atual where carga=$1",carga);
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/posicao/{carga}",async Task<IResult> (string carga) =>
        {
            var p=await Atual(db,carga);
            return p=="-" ? Results.NotFound() : Results.Text(p);
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("p4a","R4",840,"patio"));
        await Diario.Gravar(db,Relogio.Marco("p4b","R4",900,"estrada"));
        await Diario.Gravar(db,Relogio.Marco("p4c","R4",risco?960:810,"fila"));
        var atual=await mesa.Http.GetStringAsync("/posicao/R4");
        return $"{atual},{await db.Ler("select count(*) from diario where carga='R4'")}";
    }
}
