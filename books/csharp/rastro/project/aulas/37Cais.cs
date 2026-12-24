using System.Text.Json.Serialization;

public record Portao(string Id,string Carga,string Tipo,
    [property: JsonConverter(typeof(RelogioJson))] DateTimeOffset Instante);

public sealed class Cais() : Etapa(37, "201,200,400", "201,200,409")
{
    public override string Sql => """
        create table if not exists baixas(
            id text primary key,carga text not null,instante timestamptz not null)
        """;
    public static async Task<int> Importar(Banco db,Portao p)
    {
        if (p.Tipo!="saida.v1" || !Diario.InstanteValido(p.Instante) || !Diario.CargaValida(p.Carga)
            || !Diario.TextoValido(p.Id)) return 400;
        var n=await db.Mudar("""
            insert into baixas values($1,$2,$3) on conflict do nothing
            """,p.Id,p.Carga,p.Instante.UtcDateTime);
        if(n==1) return 201;
        return await db.Ler("select 1 from baixas where id=$1 and carga=$2 and instante=$3",
            p.Id,p.Carga,p.Instante.UtcDateTime)=="1" ? 200 : 409;
    }
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapPost("/doca",async (Portao p) => Results.StatusCode(await Importar(db,p)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var p=new Portao("CX9:3","CX9","saida.v1",Relogio.Marco("x","CX9",900,"via").Instante);
        Mesa.Exigir(await mesa.Post("/doca",p with {Id="CX9:3\0"})==400,"id com caractere nulo");
        var a=await mesa.Post("/doca",p);
        var b=await mesa.Post("/doca",p with { Instante=p.Instante.ToOffset(TimeSpan.FromHours(-3)) });
        var semFuso=new { p.Id,p.Carga,p.Tipo,instante="2026-12-20T15:00:00" };
        Mesa.Exigir(await mesa.Post("/doca",semFuso)==400,"portão sem fuso");
        Mesa.Exigir(await mesa.Post("/doca",p with {Carga="A/B"})==400,"código fora do contrato");
        Mesa.Exigir(await mesa.Post("/doca",p with {Instante=p.Instante.AddTicks(1)})==400,
            "precisão do portão");
        Mesa.Exigir(await mesa.Post("/doca",p with {Instante=p.Instante.AddSeconds(1)})==409,
            "mesma identidade, outro instante");
        var c=await mesa.Post("/doca",p with {Tipo=risco?"saida.v1":"saida.v2",Carga="outra"});
        return $"{a},{b},{c}";
    }
}
