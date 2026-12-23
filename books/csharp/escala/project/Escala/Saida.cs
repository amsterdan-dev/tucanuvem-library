using Npgsql;

static class Saida
{
    private sealed class BaixaInvalida : Exception;

    public static async Task Registrar(NpgsqlConnection c, string turno, string pessoa,
        string motivo = "fim")
    {
        await using var baixa = new NpgsqlCommand("""
            UPDATE presenca SET ativa = false
            WHERE turno = $1 AND pessoa = $2 AND ativa
            RETURNING old.ativa, new.ativa, new.turno, new.pessoa
            """, c);
        baixa.Parameters.AddWithValue(turno);
        baixa.Parameters.AddWithValue(pessoa);
        await using (var r = await baixa.ExecuteReaderAsync())
        {
            if (!await r.ReadAsync() || !r.GetBoolean(0) || r.GetBoolean(1) ||
                r.GetString(2) != turno || r.GetString(3) != pessoa || await r.ReadAsync())
                throw new BaixaInvalida();
        }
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
        catch (BaixaInvalida)
        {
            Console.WriteLine("Baixa sem a transição esperada");
            if (tx != null) await tx.RollbackAsync();
        }
        catch (PostgresException erro) when (erro.SqlState == "23514")
        {
            if (tx != null) await tx.RollbackAsync();
            if (erro.TableName != "recibo" || erro.ConstraintName != "recibo_motivo_check")
            {
                Console.WriteLine($"Restrição inesperada={erro.TableName}.{erro.ConstraintName}");
                return 15;
            }
            falhou = true;
            Console.WriteLine($"motivo rejeitado={erro.SqlState}");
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
