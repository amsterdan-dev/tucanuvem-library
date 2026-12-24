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
        Mesa.Exigir(await Reenvio.Reservar(db,p)==201,"reserva");
        var a = await mesa.Http.GetStringAsync("/patio");
        Mesa.Exigir(await Portaria.Mover(db,new Movimento(p.Carga,1,"patio"))==204,"entrada");
        var b = await mesa.Http.GetStringAsync("/patio");
        var saida = await Portaria.Mover(db,new Movimento(p.Carga,risco ? 1 : 2,"saiu"));
        Mesa.Exigir(saida == (risco ? 409 : 204),"versão da saída");
        var c = await mesa.Http.GetStringAsync("/patio");
        return $"{a},{b},{c}";
    }
}
