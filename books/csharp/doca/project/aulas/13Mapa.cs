public sealed class Mapa() : Etapa(13, "0,1,0", "0,1,1")
{
    public override string Sql => """
        create or replace view no_patio as
          select carga,hora,empresa from agenda where estado='patio'
        """;
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapGet("/patio",async () => await db.Ler("select count(*) from no_patio"));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        var p = new Pedido(14,"H14","Mar");
        await Reenvio.Reservar(db,p);
        var a = await mesa.Http.GetStringAsync("/patio");
        await Portaria.Mover(db,new Movimento("H14",1,"patio"));
        var b = await mesa.Http.GetStringAsync("/patio");
        await Portaria.Mover(db,new Movimento("H14",risco ? 1 : 2,"saiu"));
        var c = await mesa.Http.GetStringAsync("/patio");
        return $"0,{int.Parse(b)-int.Parse(a)},{int.Parse(c)-int.Parse(a)}";
    }
}
