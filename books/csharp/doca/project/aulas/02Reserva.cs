using System.Text.Json.Serialization;

public record Pedido([property: JsonRequired] int Hora, string Carga, string Empresa)
{
    public static bool CodigoValido(string? codigo) =>
        codigo is { Length: >= 1 and <= 64 } &&
        codigo.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    public bool Valido() => Hora is >= 0 and <= 23 &&
        CodigoValido(Carga) && !string.IsNullOrWhiteSpace(Empresa) &&
        !Empresa.Contains('\0');
}

public sealed class Reserva() : Etapa(2, "201,409", "201,201")
{
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/reservas", async Task<IResult> (Pedido p) =>
        {
            if (!p.Valido()) return Results.BadRequest();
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
        Mesa.Exigir(await mesa.Post("/reservas",new { carga="SEM",empresa="Sol" }) == 400,
            "a hora ausente virou meia-noite");
        Mesa.Exigir(await mesa.Post("/reservas",new Pedido(0,"A/2","Sol")) == 400,
            "código não cabe em um segmento da URL");
        Mesa.Exigir(await mesa.Post("/reservas",new Pedido(0,"A-0","Sol")) == 201,
            "meia-noite informada é válida");
        var um = await mesa.Post("/reservas", new Pedido(2, "A2", "Sol"));
        var dois = await mesa.Post("/reservas", new Pedido(risco ? 3 : 2, "B2", "Lua"));
        return $"{um},{dois}";
    }
}
