static partial class Razao
{
    static Task<int> Recibo(NpgsqlConnection db, string chave, long valor) =>
        Alterar(db, "insert into recibo values($1,$2) on conflict(chave) do nothing", chave, valor);
    static Task<int> Compra(NpgsqlConnection db, string chave, long valor) =>
        Alterar(db, "insert into movimento(chave,debito,credito,valor) values($1,2,3,$2)", chave, valor);
    static async Task<long> Orfaos(NpgsqlConnection db) =>
        (long)(await Valor(db, "select count(*) from recibo r left join movimento m using(chave) where m.ordem is null"))!;

    public static async Task Aula07(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        await using (var tx = await db.BeginTransactionAsync())
        {
            await Recibo(db, "cafe", 700);
            if (erro) await tx.CommitAsync();
            else await tx.RollbackAsync();
        }
        var antes = await Orfaos(db);
        Console.WriteLine($"órfãos depois do corte={antes}");
        await using (var tx = await db.BeginTransactionAsync())
        {
            await Recibo(db, "cafe", 700);
            await Compra(db, "cafe", 700);
            await tx.CommitAsync();
        }
        Exigir(antes == 0 && await Orfaos(db) == 0 && await SaldoVale(db) == 300,
            "evitar recibo sem compra");
    }
}
