using System.Text.Json.Serialization;

public record Conta(string Carga, [property: JsonRequired] int Minutos);

public sealed class Fatura() : Etapa(15, "409,201,200,1250", "409,201,409,1250")
{
    public override string Sql => """
        create table if not exists fatura(
          carga text primary key, minutos int not null, valor int not null check(valor>=0))
        """;

    public static async Task<int> Emitir(Banco db, Conta p)
    {
        if (p.Minutos is < 0 or > 1440 || !Pedido.CodigoValido(p.Carga)) return 400;
        var valor = new BlocoIniciado().Centavos(p.Minutos);
        var n = await db.Mudar("""
            insert into fatura select carga,$2,$3 from agenda
            where carga=$1 and estado='saiu' on conflict do nothing
            """,p.Carga,p.Minutos,valor);
        if (n == 1) return 201;
        return await db.Ler("select 1 from fatura where carga=$1 and minutos=$2",p.Carga,p.Minutos)
            == "1" ? 200 : 409;
    }
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/faturas",async (Conta p) => Results.StatusCode(await Emitir(db,p)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Reenvio.Reservar(db,new Pedido(15,"F15","Mar"));
        var p = new Conta("F15",31);
        await Portaria.Mover(db,new Movimento("F15",1,"patio"));
        var a = await mesa.Post("/faturas", p);
        await Portaria.Mover(db,new Movimento("F15",2,"saiu"));
        Mesa.Exigir(await mesa.Post("/faturas",new { carga=p.Carga })==400,
            "duração ausente virou fatura");
        Mesa.Exigir(await db.Ler("select count(*) from fatura where carga='F15'")=="0",
            "a recusa gravou uma fatura");
        var b = await mesa.Post("/faturas", p);
        var c = await mesa.Post("/faturas", p with { Minutos = risco ? 32 : 31 });
        Mesa.Exigir(await db.Ler("select minutos from fatura where carga='F15'")=="31",
            "a repetição trocou a duração");
        return $"{a},{b},{c},{await db.Ler("select valor from fatura where carga='F15'")}";
    }
}
