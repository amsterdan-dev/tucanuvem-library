static partial class Legado
{
    static async Task Ponte(NpgsqlConnection db)
    {
        await Alterar(db,"""
            create or replace function decifrar(text) returns text
            language sql immutable as $$
              select case rtrim($1,' ') when 'L' then 'lavando'
                when 'P' then 'pronta' when 'E' then 'entregue' end
            $$;
            create or replace function espelhar() returns trigger
            language plpgsql as $$
            begin
              new.estado := decifrar(new.selo);
              if tg_op = 'UPDATE' then
                if decifrar(old.selo) = 'entregue' and new.estado is distinct from 'entregue' then
                  raise exception 'peça já entregue' using errcode='23514';
                end if;
              end if;
              return new;
            end $$;
            create trigger manter before insert or update on ficha
              for each row execute function espelhar();
            """);
    }

    static async Task<string?> Estado(NpgsqlConnection db, int id) =>
        await Valor(db,"select estado from ficha where id=$1",id) as string;

    public static async Task Aula07(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await Expandir(db);
        if (!erro)
        {
            await Ponte(db);
            foreach (var selo in new[] { "L ", "P  ", "E ", " P", "X" })
                Exigir((await Valor(db,"select decifrar($1)",selo) as string) == Traduzir(selo),
                    "traduzir as mesmas etiquetas em SQL e C#");
        }
        await Turno(41,"P ");
        var gravado = await Estado(db,41);
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db,"update ficha set selo='E' where id=41");
        var interno = await Estado(db,41);
        var fora = await Anterior(41);
        await tx.RollbackAsync();
        var final = await Estado(db,41);
        Console.WriteLine($"{gravado} -> {interno} fora={fora.Corpo} -> {final}");
        if (erro && (gravado != null || interno != null || final != null || fora != Sim || await Anterior(41) != Sim))
            throw new Exception("controle da transação sem ponte");
        Exigir(gravado == "pronta" && interno == "entregue" && fora == Sim &&
            final == "pronta" && await Anterior(41) == Sim, "refletir somente gravações confirmadas");
    }
}
