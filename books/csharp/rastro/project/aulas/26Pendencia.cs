public sealed class Pendencia() : Etapa(26, "1", "0")
{
    public override string Sql => """
        create table if not exists pendente(id text primary key references diario(id) on delete cascade);
        create or replace function acordar() returns trigger language plpgsql as $$
        begin
          insert into pendente values(new.id);
          return new;
        end $$;
        create or replace trigger acordar after insert on diario
          for each row execute function acordar()
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        var evento=Relogio.Marco("p26","T26",15,"ponte");
        await Diario.Gravar(db,evento);
        await Diario.Gravar(db,evento);
        if(risco) await db.Mudar("delete from pendente where id='p26'");
        return await db.Ler("select count(*) from pendente where id='p26'");
    }
}
