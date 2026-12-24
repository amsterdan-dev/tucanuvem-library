static partial class Condominio
{
    static async Task Definir(NpgsqlConnection db, string empresa, bool local = true)
    {
        await Valor(db, "SELECT set_config('app.empresa',$1,$2)", empresa, local);
    }

    static async Task<long> Contar(NpgsqlConnection db) =>
        (long)(await Valor(db, "SELECT count(*) FROM fichas"))!;

    public static async Task Aula05(bool erro, string[] args)
    {
        await Preparar();
        await using var db = await Abrir(erro ? "postgres" : "atendente");
        await using var tx = await db.BeginTransactionAsync();
        long antes = await Contar(db);
        await Definir(db, "ipe");
        long depois = await Contar(db);
        string? servico = await Valor(db, "SELECT servico FROM fichas WHERE numero=7") as string;
        Console.WriteLine($"sem contexto={antes} com contexto={depois}");
        if (erro && (antes != 2 || depois != 2))
            throw new Exception("controle da consulta administrativa");
        Exigir(antes == 0 && depois == 1 && servico == "Pintura", "consulta ampla");
        int inseridas = await Alterar(db, "INSERT INTO fichas(empresa,numero,servico) VALUES ('ipe',8,'Teste')");
        if (inseridas != 1) throw new Exception("controle da inclusão local");
        Console.WriteLine("inclusão da Ipê autorizada");
        try
        {
            await Alterar(db, "INSERT INTO fichas(empresa,numero,servico) VALUES ('mare',8,'Indevida')");
            throw new Exception("escrita indevida");
        }
        catch (PostgresException e) when (e.SqlState == "42501")
        {
            Console.WriteLine($"escrita bloqueada={e.SqlState}");
        }
        await tx.RollbackAsync();
    }
}
