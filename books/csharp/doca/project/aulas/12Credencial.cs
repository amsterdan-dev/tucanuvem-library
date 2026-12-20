public record Chegada(string Carga, string Nome);

public sealed class Credencial() : Etapa(12, "403,204", "204,409")
{
    public override string Sql => """
        create table if not exists condutor(
            carga text primary key references agenda(carga), nome text not null)
        """;
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/entrada", async (Chegada c) =>
        {
            if (string.IsNullOrWhiteSpace(c.Carga) || string.IsNullOrWhiteSpace(c.Nome))
                return Results.StatusCode(400);
            var ok = await db.Ler("select 1 from condutor where carga=$1 and nome=$2", c.Carga,c.Nome);
            return Results.StatusCode(ok == "1"
                ? await Portaria.Mover(db,new Movimento(c.Carga,1,"patio")) : 403);
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Reenvio.Reservar(db,new Pedido(13,"H13","Mar"));
        await db.Mudar("insert into condutor values('H13','Lia')");
        var a = await mesa.Post("/entrada",new Chegada("H13",risco ? "Lia" : "Ana"));
        var b = await mesa.Post("/entrada",new Chegada("H13","Lia"));
        return $"{a},{b}";
    }
}
