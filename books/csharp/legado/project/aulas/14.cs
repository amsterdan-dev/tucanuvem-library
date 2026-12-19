static partial class Legado
{
    static async Task Inverter(NpgsqlConnection db)
    {
        await Alterar(db,"""
            create or replace function espelhar() returns trigger
            language plpgsql as $$
            begin
              if tg_op = 'UPDATE' then
                if new.selo is distinct from old.selo then
                  raise exception 'turno antigo' using errcode='55000';
                end if;
              elsif new.selo is not null then
                raise exception 'inserção antiga' using errcode='55000';
              end if;
              new.selo := case new.estado when 'lavando' then 'L'
                when 'pronta' then 'P' when 'entregue' then 'E' end;
              return new;
            end $$;
            """);
    }

    static async Task<int> Baixar(int id)
    {
        await using var db = await Abrir();
        return await Alterar(db,"""
            update ficha set estado='entregue' where id=$1 and estado='pronta'
            """,id) == 1 ? 204 : 409;
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        if (!erro) await Inverter(db);
        int resposta = await Baixar(42);
        var visto = await Anterior(42);
        string tardio = await Codigo(() => Turno(42,"L"));
        Console.WriteLine($"baixa={resposta} leitura antiga={visto.Corpo} turno={tardio}");
        Exigir(resposta == 204 && visto == Nao && tardio == "55000" &&
            await Estado(db,42) == "entregue" && await Baixar(42) == 409, "proteger a nova autoridade de escrita");
    }
}
