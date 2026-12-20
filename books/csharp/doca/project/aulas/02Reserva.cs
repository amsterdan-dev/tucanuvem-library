public record Pedido(int Hora, string Carga, string Empresa);

public sealed class Reserva() : Etapa(2, "201,409", "201,201")
{
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/reservas", async Task<IResult> (Pedido p) =>
        {
            if (p.Hora is < 0 or > 23 || string.IsNullOrWhiteSpace(p.Carga)
                || string.IsNullOrWhiteSpace(p.Empresa)) return Results.BadRequest();
            return await Gravar(db, p) == 1
                ? Results.Created($"/agenda/{p.Hora}", p) : Results.Conflict();
        });
    }

    internal static Task<int> Gravar(Banco db, Pedido p) => db.Mudar("""
        insert into agenda(hora,carga,empresa) values($1,$2,$3)
        on conflict do nothing
        """, p.Hora, p.Carga, p.Empresa);

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var um = await mesa.Post("/reservas", new Pedido(2, "A2", "Sol"));
        var dois = await mesa.Post("/reservas", new Pedido(risco ? 3 : 2, "B2", "Lua"));
        return $"{um},{dois}";
    }
}
