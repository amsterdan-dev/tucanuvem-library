public sealed class Perimetro() : Etapa(29, "404,404,200", "401,404,200")
{
    public override int[] Substitui => [9,12];
    public override void Mapear(WebApplication app,Banco db)
    {
        // As rotas de entrada antigas saem de circulação.
        app.UseRouting();
        app.Use(async (ctx,next) =>
        {
            var modelo = (ctx.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
            if (modelo is "/mover" or "/entrada")
            {
                ctx.Response.StatusCode=404;
                return;
            }
            await next(ctx);
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        Mesa.Exigir(await Reenvio.Reservar(mesa.Db,new Pedido(1,"X","Lua"))==201,"carga de controle");
        await mesa.Db.Mudar("insert into condutor values('X','Ana')");
        var a = await mesa.Post(risco ? "/operacao" : "/mover",new Movimento("X",1,"patio"));
        var b = await mesa.Post("/entrada",new Chegada("X","Ana"));
        Mesa.Exigir(await mesa.Db.Ler("select estado || versao from agenda where carga='X'")
            == "reservada1","rota antiga alterou a reserva");
        using var c = await mesa.Http.GetAsync("/agenda/1");
        return $"{a},{b},{(int)c.StatusCode}";
    }
}
