public sealed class Historico() : Etapa(11, "reservada>patio>saiu", "reservada>patio")
{
    public override string Sql => """
        create table if not exists passagem(
          carga text, versao int, estado text not null, instante timestamptz not null default now(),
          primary key(carga,versao));
        create or replace function registrar() returns trigger language plpgsql as $$
        begin
          insert into passagem(carga,versao,estado) values(new.carga,new.versao,new.estado);
          return new;
        end $$;
        create or replace trigger registrar after insert or update of estado on agenda
          for each row execute function registrar()
        """;

    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapGet("/historico/{carga}",async (string carga) =>
            await db.Ler("select string_agg(estado,'>' order by versao) from passagem where carga=$1",carga));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        var p = new Pedido(12,"H12","Mar");
        Mesa.Exigir(await Reenvio.Reservar(db,p)==201,"reserva");
        Mesa.Exigir(await Portaria.Mover(db,new Movimento(p.Carga,1,"patio"))==204,"entrada");
        var saida = await Portaria.Mover(db,new Movimento(p.Carga,risco ? 1 : 2,"saiu"));
        Mesa.Exigir(saida == (risco ? 409 : 204),"versão da saída");
        return await mesa.Http.GetStringAsync("/historico/H12");
    }
}
