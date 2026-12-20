public sealed class Reenvio() : Etapa(6, "201,200,409", "201,200,200")
{
    public static async Task<int> Reservar(Banco db, Pedido p)
    {
        var codigo = await new Programar(new AgendaSql(db)).Executar(p);
        if (codigo != 409) return codigo;
        var igual = await db.Ler("""
            select 1 from agenda where carga=$1 and hora=$2 and empresa=$3
            """, p.Carga, p.Hora, p.Empresa);
        return igual == "1" ? 200 : 409;
    }

    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/v2/turnos", async (Pedido p) => Results.StatusCode(await Reservar(db,p)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var p = new Pedido(9, "CX9", "Sol");
        var a = await mesa.Post("/v2/turnos", p);
        var b = await mesa.Post("/v2/turnos", p);
        var c = await mesa.Post("/v2/turnos", p with { Empresa = risco ? "Sol" : "Lua" });
        return $"{a},{b},{c}";
    }
}
