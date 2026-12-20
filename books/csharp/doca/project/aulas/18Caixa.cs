public sealed class Caixa() : Etapa(18, "1,1", "0,0")
{
    public override string Sql => """
        create table if not exists caixa(
          id text primary key, corpo jsonb not null,
          entregue boolean not null default false, tentativas int not null default 0);
        create or replace function enfileirar() returns trigger language plpgsql as $$
        declare chave text := new.carga || ':' || new.versao;
        begin
          insert into caixa(id,corpo)
          values(chave,jsonb_build_object('tipo','saida.v1','id',chave,
              'carga',new.carga,'instante',new.instante));
          return new;
        end $$;
        create or replace trigger publicar after insert on passagem
          for each row when(new.estado='saiu') execute function enfileirar()
        """;
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapGet("/eventos/{id}", async Task<IResult> (string id) =>
        {
            var json = await db.Ler("select corpo::text from caixa where id=$1",id);
            return json == "-" ? Results.NotFound() : Results.Text(json,"application/json");
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Reenvio.Reservar(db,new Pedido(17,"S17","Mar"));
        await Portaria.Mover(db,new Movimento("S17",1,"patio"));
        await using (var c = await db.Abrir())
        {
            await using var t = await c.BeginTransactionAsync();
            await using var cmd = Banco.Comando(c,"update agenda set estado='saiu',versao=3 where carga='S17'");
            await cmd.ExecuteNonQueryAsync();
            if (!risco) await t.CommitAsync();
        }
        var saiu = await db.Ler("select count(*) from agenda where carga='S17' and estado='saiu'");
        var aviso = await db.Ler("select count(*) from caixa where id='S17:3'");
        return $"{saiu},{aviso}";
    }
}
