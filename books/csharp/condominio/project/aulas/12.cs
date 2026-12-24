static partial class Condominio
{
    static async Task Cadastrar(NpgsqlConnection db, bool parar, bool abrirAntes)
    {
        await Alterar(db, """
            INSERT INTO clientes VALUES ('sol',1,false) ON CONFLICT(empresa) DO NOTHING
            """);
        if (abrirAntes) await Alterar(db, "UPDATE clientes SET pronta=true WHERE empresa='sol'");
        if (parar) return;
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db, """
            ALTER TABLE clientes ADD COLUMN IF NOT EXISTS faixa text;
            UPDATE clientes SET faixa='Básico', versao=2, pronta=true
                WHERE empresa='sol' AND versao=1;
            """);
        await tx.CommitAsync();
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await using var db = await Abrir("postgres");
        await Alterar(db, """
            DROP TABLE IF EXISTS clientes;
            CREATE TABLE clientes(empresa text PRIMARY KEY, versao int, pronta bool);
            INSERT INTO clientes VALUES('ipe',1,true)
            """);
        await Cadastrar(db, true, erro);
        var apareceu = (bool)(await Valor(db, "SELECT pronta FROM clientes WHERE empresa='sol'"))!;
        await Cadastrar(db, false, false);
        var novas = await Valor(db, """
            SELECT count(*) FROM clientes WHERE empresa='sol' AND pronta AND versao=2 AND faixa='Básico'
            """);
        if (novas is not 1L) throw new Exception("retomada pendente");
        await Alterar(db, "UPDATE clientes SET faixa='Equipe' WHERE empresa='sol'");
        await Cadastrar(db, false, false);
        if (await Valor(db, "SELECT faixa FROM clientes WHERE empresa='sol' AND pronta AND versao=2") is not "Equipe")
            throw new Exception("plano reescrito");
        var antiga = await Valor(db, "SELECT versao FROM clientes WHERE empresa='ipe' AND pronta");
        Console.WriteLine($"na pausa={apareceu} novas={novas} Ipê=v{antiga}");
        if (antiga is not 1 || (erro && !apareceu))
            throw new Exception("controle da abertura e da vizinha");
        Exigir(!apareceu && novas is 1L && antiga is 1, "abertura prematura");
    }
}
