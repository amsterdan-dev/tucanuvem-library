public sealed class ConflitoDeLote(Exception causa)
    : InvalidOperationException("há efeito anterior para uma tarefa pendente",causa) { }

public sealed class Consumidor() : Etapa(27, "1,0", "0,1")
{
    public override string Sql => """
        create table if not exists processado(
          id text primary key,carga text not null,instante timestamptz not null,decimos int not null)
        """;
    public static async Task<int> Avancar(Banco db,string carga,bool interromper=false)
    {
        await using var c=await db.Abrir();
        await using var tx=await c.BeginTransactionAsync();
        await using var cmd=Banco.Comando(c,"""
            with lote as (
              select p.id from pendente p join diario d using(id)
              where carga=$1 order by numero limit 100 for update of p skip locked
            ), retirados as (
              delete from pendente where id in (select id from lote) returning id
            )
            insert into processado select id,carga,instante,decimos
            from retirados join diario using(id)
            """,carga);
        int n;
        try { n=await cmd.ExecuteNonQueryAsync(); }
        catch (PostgresException e) when (e.SqlState==PostgresErrorCodes.UniqueViolation
            && e.ConstraintName=="processado_pkey")
        {
            throw new ConflitoDeLote(e);
        }
        if (interromper) return 0;
        await tx.CommitAsync();
        return n;
    }
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapPost("/processar/{carga}",async Task<IResult> (string carga) =>
        {
            try { return Results.Ok(await Avancar(db,carga)); }
            catch (ConflitoDeLote) { return Results.Conflict(); }
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        Mesa.Exigir(await Diario.Gravar(db,Relogio.Marco("par","D27",834,"via",50))==201,
            "faltou a vizinha do lote");
        Mesa.Exigir(await Diario.Gravar(db,Relogio.Marco("dif","D27",835,"via",95))==201,
            "faltou a leitura em conflito");
        await db.Mudar("""
            insert into processado select id,carga,instante,45 from diario where id='dif'
            """);
        Mesa.Exigir(await mesa.Post("/processar/D27",new {})==409,"conflito oculto no lote");
        Mesa.Exigir(await db.Ler("""
            select count(*) from pendente join processado using(id)
            where id='dif' and decimos=45
            """)=="1","conflito consumiu a pendência");
        Mesa.Exigir(await db.Ler("""
            select count(*) from pendente p left join processado r using(id)
            where p.id='par' and r.id is null
            """)=="1","a tarefa vizinha escapou do lote");
        await db.Mudar("delete from processado where id='dif'");
        Mesa.Exigir(await Avancar(db,"D27")==2,"recuperação do lote");
        Mesa.Exigir(await db.Ler("""
            select count(*) from processado r left join pendente p using(id)
            where r.carga='D27' and p.id is null
              and (r.id,r.decimos) in (('par',50),('dif',95))
            """)=="2","efeitos do lote recuperado");

        await Diario.Gravar(db,Relogio.Marco("q27","T27",835,"via",95));
        await using (var c=await db.Abrir())
        {
            await using var t=await c.BeginTransactionAsync();
            await using var cmd=Banco.Comando(c,"select id from pendente where id='q27' for update");
            Mesa.Exigir((string?)await cmd.ExecuteScalarAsync()=="q27","primeiro trabalhador");
            Mesa.Exigir(await Avancar(db,"T27")==0,"pulou a pendência bloqueada");
        }
        await Avancar(db,"T27",risco);
        var n=await db.Ler("select count(*) from processado where id='q27'");
        var p=await db.Ler("select count(*) from pendente where id='q27'");
        return $"{n},{p}";
    }
}
