static partial class Legado
{
    static async Task<int> Lote(NpgsqlConnection db) => await Alterar(db,"""
        with grupo as (
          select id from ficha
          where estado is null and decifrar(selo) is not null
          order by id limit 2 for update skip locked
        )
        update ficha f set estado=decifrar(f.selo) from grupo g where f.id=g.id
        """);

    static async Task<int> Varrer(NpgsqlConnection db)
    {
        int total = 0, n;
        while ((n = await Lote(db)) != 0) total += n;
        return total;
    }

    static async Task Iniciar(NpgsqlConnection db)
    {
        await Preparar(db);
        await Expandir(db);
        await Ponte(db);
    }

    public static async Task Aula08(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Iniciar(db);
        await using var turno = await Abrir();
        await using var tx = await turno.BeginTransactionAsync();
        await Valor(turno,"select id from ficha where id=41 for update");
        int primeiro = await Varrer(db);
        long faltam = await Pendentes(db);
        await tx.CommitAsync();
        int repetido = erro ? 0 : await Varrer(db);
        Console.WriteLine($"antes={primeiro} lacunas={faltam} retomada={repetido}");
        Exigir(primeiro == 3 && faltam == 2 && repetido == 1 &&
            await Pendentes(db) == 1 && await Estado(db,44) is null &&
            await Varrer(db) == 0, "voltar à linha que estava ocupada");
    }
}
