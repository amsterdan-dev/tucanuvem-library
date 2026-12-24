static partial class Legado
{
    static async Task ExigirEstado(NpgsqlConnection db)
    {
        await Alterar(db,"""
            alter table ficha validate constraint conhecido;
            alter table ficha add constraint corresponde
              check (estado is not distinct from decifrar(selo)) not valid;
            alter table ficha validate constraint corresponde;
            alter table ficha alter column estado set not null;
            """);
    }

    static Task<int> Corrigir44(NpgsqlConnection db) =>
        Alterar(db,"""
            update ficha set selo='L' where id=44 and selo=' P' and estado is null
            """);

    static async Task Conferir44(NpgsqlConnection db)
    {
        Exigir(await Corrigir44(db) == 1,"conferir o registro original da 44");
    }

    static async Task Migrar(NpgsqlConnection db)
    {
        await Iniciar(db);
        await Varrer(db);
        await Conferir44(db);
        await ExigirEstado(db);
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Iniciar(db);
        await Varrer(db);
        await Turno(44,"X");
        int desconhecida = await Corrigir44(db);
        Console.WriteLine($"outra pendência corrigida={desconhecida}");
        Exigir(desconhecida == 0 && await Estado(db,44) is null &&
            await Valor(db,"select selo from ficha where id=44") is "X",
            "preservar até uma mudança sem tradução");
        await Turno(44,"P");
        int corrigidas = await Corrigir44(db);
        Console.WriteLine($"correção atrasada={corrigidas}");
        Exigir(corrigidas == 0 && await Estado(db,44) == "pronta" && await Anterior(44) == Sim,
            "preservar uma decisão posterior à varredura");

        await Iniciar(db);
        await Varrer(db);
        if (!erro) await Conferir44(db);
        var fechamento = await Codigo(() => ExigirEstado(db));
        var turno = await Codigo(() => Turno(41,"X"));
        Console.WriteLine($"restrição={fechamento} selo estranho={turno}");
        if (erro && (fechamento != "23502" || turno != "aceito" || await Pendentes(db) != 2))
            throw new Exception("controle do fechamento pendente");
        if (!erro)
            Exigir(await Valor(db,"""
                select count(*) = 2 and bool_and(convalidated) from pg_constraint
                where conrelid = 'ficha'::regclass and conname in ('conhecido','corresponde')
                """) is true, "validar as duas restrições para as fichas anteriores");
        Exigir(fechamento == "aceito" && turno == "23502" &&
            await Estado(db,44) == "lavando" && await Pendentes(db) == 0, "comprovar a exceção antes de exigir o estado");
    }
}
