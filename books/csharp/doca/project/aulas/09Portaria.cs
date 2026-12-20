public record Movimento(string Carga, int Versao, string Destino);

public sealed class Portaria() : Etapa(9, "204,409", "204,204")
{
    public static async Task<int> Mover(Banco db, Movimento m)
    {
        if (string.IsNullOrWhiteSpace(m.Carga)) return 400;
        var de = await db.Ler("select estado from agenda where carga=$1", m.Carga);
        if (de == "-") return 404;
        if (!Fluxo.Permite(de,m.Destino)) return 409;
        var n = await db.Mudar("""
            update agenda set estado=$1, versao=versao+1
            where carga=$2 and estado=$3 and versao=$4
            """,m.Destino,m.Carga,de,m.Versao);
        return n == 1 ? 204 : 409;
    }
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/mover", async (Movimento m) => Results.StatusCode(await Mover(db,m)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var p = new Pedido(10, "PX10", "Sul");
        await Reenvio.Reservar(mesa.Db,p);
        var a = await mesa.Post("/mover", new Movimento(p.Carga,1,"patio"));
        var b = await mesa.Post("/mover", new Movimento(p.Carga,risco ? 2 : 1,"saiu"));
        return $"{a},{b}";
    }
}
