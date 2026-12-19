static partial class Razao
{
    static async Task<bool> Negada(NpgsqlConnection db, string sql)
    {
        try { await Alterar(db, sql); return false; }
        catch (PostgresException e) when (e.SqlState == "42501") { return true; }
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        await Pagar("suco",200);
        if (await Valor(db,"select 1 from pg_roles where rolname='conferencia'") == null)
            await Alterar(db, "create role conferencia nologin");
        await Alterar(db, "grant select on movimento,recibo,pernas to conferencia");
        if (erro) await Alterar(db, "grant delete on movimento to conferencia");
        await using var leitor = await Abrir();
        await Alterar(leitor, "set role conferencia");
        long saldo = await SaldoVale(leitor);
        bool bloqueouEdicao = await Negada(leitor, "update movimento set credito=1 where chave='suco'");
        bool bloqueouExclusao = await Negada(leitor, "delete from movimento where chave='suco'");
        Console.WriteLine($"leu={saldo} bloqueou update={bloqueouEdicao} bloqueou delete={bloqueouExclusao}");
        Exigir(saldo == 800 && bloqueouEdicao && bloqueouExclusao && await Orfaos(db) == 0,
            "proteger o histórico contra o operador");
    }
}
