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
            from retirados join diario using(id) on conflict do nothing
            """,carga);
        int n=await cmd.ExecuteNonQueryAsync();
        if (interromper) return 0;
        await tx.CommitAsync();
        return n;
    }
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapPost("/processar/{carga}",(string carga) => Avancar(db,carga));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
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
