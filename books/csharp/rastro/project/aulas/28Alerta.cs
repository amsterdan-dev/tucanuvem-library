public sealed class Alerta() : Etapa(28, "alarme,1", "normal,0")
{
    public override string Sql => """
        create or replace view alertas as
            select id,carga,instante,decimos from processado where decimos>80
        """;
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/alertas/{carga}",async (string carga) =>
            await db.Ler("select case when exists(select from alertas where carga=$1) then 'alarme' else 'normal' end",carga));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("q28","T28",835,"via",risco ? 80:81));
        await Consumidor.Avancar(db,"T28");
        await Consumidor.Avancar(db,"T28");
        var status=await mesa.Http.GetStringAsync("/alertas/T28");
        return $"{status},{await db.Ler("select count(*) from alertas where carga='T28'")}";
    }
}
