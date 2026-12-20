public sealed class Diario() : Etapa(2, "201,400", "201,201")
{
    public override string Sql => """
        create table if not exists diario(
          id text primary key, carga text not null, instante timestamptz not null,
          ponto text not null, decimos int not null check(decimos between -800 and 800),
          recebido timestamptz not null default clock_timestamp(),
          numero bigint generated always as identity unique);
        create table if not exists identidades(
            id text constraint identidade_unica primary key);
        create or replace function lembrar() returns trigger language plpgsql as $$
        begin
          insert into identidades values(new.id);
          return new;
        end $$;
        create or replace trigger lembrar after insert on diario
          for each row execute function lembrar()
        """;
    public static async Task<int> Gravar(Banco db,Leitura l)
    {
        if (string.IsNullOrWhiteSpace(l.Id) || string.IsNullOrWhiteSpace(l.Carga) ||
            string.IsNullOrWhiteSpace(l.Ponto) || l.Ponto=="-" || l.Instante==default ||
            l.Decimos is < -800 or > 800) return 400;
        try
        {
            var n=await db.Mudar("""
                insert into diario(id,carga,instante,ponto,decimos)
                values($1,$2,$3,$4,$5) on conflict(id) do nothing
                """,l.Id,l.Carga,l.Instante.UtcDateTime,l.Ponto,l.Decimos);
            if (n==1) return 201;
        }
        catch(PostgresException e) when (e.SqlState==PostgresErrorCodes.UniqueViolation
            && e.ConstraintName=="identidade_unica")
        {
            return 410;
        }
        var igual=await db.Ler("""
            select 1 from diario where id=$1 and carga=$2 and instante=$3
            and ponto=$4 and decimos=$5
            """,l.Id,l.Carga,l.Instante.UtcDateTime,l.Ponto,l.Decimos);
        return igual=="1" ? 200 : 409;
    }

    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapPost("/leituras",async (Leitura l) => Results.StatusCode(await Gravar(db,l)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var x=Relogio.Marco("d1","R2",840,"patio");
        var a=await mesa.Post("/leituras",x);
        var b=await mesa.Post("/leituras",x with { Id="d2",Decimos=risco?50:5000 });
        return $"{a},{b}";
    }
}
