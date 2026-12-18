using Npgsql;

static class Lote
{
    public static async Task<int> Importar(NpgsqlDataSource fonte, bool ponto)
    {
        await using var c = await fonte.OpenConnectionAsync();
        await Dados.Preparar(c, "lote");
        const string sql = "INSERT INTO presenca(turno,pessoa) VALUES ('lote',$1)";
        string passo = "sem-erro";
        await using (var tx = await c.BeginTransactionAsync())
        {
            await Dados.Gravar(c, sql, "Ana");
            if (ponto) await tx.SaveAsync("convidados");
            try
            {
                await Dados.Gravar(c, sql, "Bia");
                await Dados.Gravar(c, sql, "Lia");
            }
            catch (PostgresException e) when (
                e.SqlState == "23505" && e.ConstraintName == "presenca_pkey")
            {
                Console.WriteLine($"duplicada={e.SqlState}");
                if (ponto)
                {
                    await tx.RollbackAsync("convidados");
                    await tx.ReleaseAsync("convidados");
                    passo = "parcial";
                }
            }
            try
            {
                await Dados.Gravar(c, sql, "Zeca");
                await tx.CommitAsync();
            }
            catch (PostgresException e) when (e.SqlState == "25P02")
            {
                passo = e.SqlState;
                await tx.RollbackAsync();
            }
        }
        await using var fiscal = await fonte.OpenConnectionAsync();
        string pessoas = await Relatorio.Lista(fiscal, "lote");
        Console.WriteLine($"continuação={passo} lista=[{pessoas}]");
        return (passo, pessoas) switch
        {
            ("25P02", "Lia, Rui") => 32,
            ("parcial", "Ana, Lia, Rui, Zeca") => 0,
            _ => 33
        };
    }
}
