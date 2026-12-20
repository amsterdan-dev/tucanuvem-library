public sealed class Papeis() : Etapa(28, "401,403,204", "401,204,409")
{
    public override string Sql => """
        create table if not exists cracha(chave text primary key, papel text not null)
        """;
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapPost("/operacao",async (Movimento m) =>
            Results.StatusCode(await Portaria.Mover(db,m)))
            .AddEndpointFilter(async (ctx, next) =>
            {
                var chave = ctx.HttpContext.Request.Headers["X-Turno"].ToString();
                var papel = await db.Ler("select papel from cracha where chave=$1",chave);
                if (papel == "-") return Results.Unauthorized();
                if (papel != "portao") return Results.StatusCode(403);
                return await next(ctx);
            });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        var chave = Guid.NewGuid().ToString("N");
        var ver = Guid.NewGuid().ToString("N");
        await db.Mudar("insert into cracha values($1,'portao'),($2,'consulta')",chave,ver);
        await Reenvio.Reservar(db,new Pedido(21,"U21","Lua"));
        async Task<int> Bater(string? token)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post,"/operacao")
                { Content=JsonContent.Create(new Movimento("U21",1,"patio")) };
            if (token != null) req.Headers.Add("X-Turno",token);
            using var res = await mesa.Http.SendAsync(req);
            return (int)res.StatusCode;
        }
        return $"{await Bater(null)},{await Bater(risco ? chave : ver)},{await Bater(chave)}";
    }
}
