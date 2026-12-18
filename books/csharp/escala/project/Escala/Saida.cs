using Npgsql;

static class Saida
{
    public static async Task Registrar(NpgsqlConnection c, string turno, string pessoa,
        string motivo = "fim")
    {
        int linhas = await Dados.Gravar(c, """
            UPDATE presenca SET ativa = false
            WHERE turno = $1 AND pessoa = $2 AND ativa
            """, turno, pessoa);
        if (linhas != 1) throw new InvalidOperationException("Presença indisponível");
        await Dados.Gravar(c, """
            INSERT INTO recibo (turno, pessoa, motivo) VALUES ($1, $2, $3)
            """, turno, pessoa, motivo);
    }

    public static async Task<int> Provar(NpgsqlDataSource fonte, string modo)
    {
        const string turno = "oficina";
        await using var c = await fonte.OpenConnectionAsync();
        await Dados.Preparar(c, turno);
        await using var tx = modo == "solta" ? null : await c.BeginTransactionAsync();
        bool falhou = false;
        try
        {
            await Registrar(c, turno, "Lia", modo == "valida" ? "fim" : " ");
            if (tx != null) await tx.CommitAsync();
        }
        catch (PostgresException erro) when (erro.SqlState == "23514")
        {
            falhou = true;
            Console.WriteLine($"motivo rejeitado={erro.SqlState}");
            if (tx != null) await tx.RollbackAsync();
        }

        await using var auditor = await fonte.OpenConnectionAsync();
        int ativas = await Dados.Contar(auditor, turno);
        int recibos = await Dados.Contar(auditor, turno, true);
        Console.WriteLine($"ativas={ativas} recibos={recibos}");
        return (falhou, ativas, recibos) switch
        {
            (true, 1, 0) => 14,
            (true, 2, 0) when modo == "atomica" => 0,
            (false, 1, 1) when modo == "valida" => 0,
            _ => 15
        };
    }
}
