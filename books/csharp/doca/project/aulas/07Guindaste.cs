public record Uso(int Inicio, int Fim, string Carga);

public sealed class Guindaste() : Etapa(7, "1,0,1", "1,1,0")
{
    public override string Sql => """
        create table if not exists equipamento(
            uso int4range not null check(not isempty(uso)),
            carga text unique not null, exclude using gist(uso with &&))
        """;

    public static Task<int> Ocupar(Banco db, int inicio, int fim, string carga) =>
        db.Mudar("""
            insert into equipamento values(int4range($1,$2,'[)'),$3)
            on conflict do nothing
            """, inicio, fim, carga);

    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/guindaste", async Task<IResult> (Uso u) =>
        {
            if (u.Inicio < 0 || u.Fim > 1440 || u.Inicio >= u.Fim ||
                string.IsNullOrWhiteSpace(u.Carga)) return Results.BadRequest();
            return Results.StatusCode(await Ocupar(db,u.Inicio,u.Fim,u.Carga) == 1 ? 201 : 409);
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var a = await Ocupar(mesa.Db, 60, 90, "G1");
        var b = await Ocupar(mesa.Db, risco ? 90 : 89, 95, "G2");
        var c = await Ocupar(mesa.Db, 90, 110, "G3");
        return $"{a},{b},{c}";
    }
}
