using Npgsql;

static class Memoria
{
    public static async Task<int> Medir(NpgsqlDataSource fonte, bool marcar)
    {
        const string turno = "memoria";
        await using var c = await fonte.OpenConnectionAsync();
        if (marcar)
        {
            await Pedidos.Preparar(fonte, turno);
            await Dados.Gravar(c, """
                CREATE TABLE IF NOT EXISTS marco (
                    nome text PRIMARY KEY, inicio timestamptz NOT NULL
                );
                INSERT INTO marco VALUES ('ensaio',pg_postmaster_start_time())
                ON CONFLICT (nome) DO UPDATE SET inicio=excluded.inicio;
                """);
            var primeira = await Pedidos.Sair(fonte, turno, "Lia", "m1");
            if (primeira != new Resposta("liberada", false)) return 38;
            await using var tx = await c.BeginTransactionAsync();
            await Saida.Registrar(c, turno, "Rui");
            await tx.RollbackAsync();
        }

        await using var cmd = new NpgsqlCommand("""
            SELECT inicio <> pg_postmaster_start_time(),
                   current_setting('fsync'), current_setting('synchronous_commit'),
                   (SELECT relpersistence FROM pg_class WHERE oid='pedido'::regclass)::text
            FROM marco WHERE nome='ensaio'
            """, c);
        bool mudou;
        await using (var r = await cmd.ExecuteReaderAsync())
        {
            if (!await r.ReadAsync()) return 38;
            mudou = r.GetBoolean(0);
            Console.WriteLine($"reiniciou={mudou} fsync={r[1]} synchronous_commit={r[2]} tipo={r[3]}");
            if (r.GetString(1) != "on" || r.GetString(2) != "on" ||
                r.GetString(3) != "p") return 38;
        }
        async Task<bool> Integro()
        {
            await using var totalPedidos = new NpgsqlCommand("""
                SELECT count(*) = 1 AND count(*) FILTER (
                    WHERE p.chave='m1' AND p.pessoa='Lia' AND p.resultado='liberada'
                      AND r.pessoa IS NOT NULL) = 1
                FROM pedido p LEFT JOIN recibo r USING (turno,pessoa)
                WHERE p.turno='memoria'
                """, c);
            return await totalPedidos.ExecuteScalarAsync() is true &&
                await Relatorio.Lista(c, turno) == "Rui" && await Cobertura.Auditar(fonte, turno) == 0;
        }

        if (!await Integro()) return 38;
        if (marcar) return 0;
        if (!mudou) return 37;
        var resposta = await Pedidos.Sair(fonte, turno, "Lia", "m1");
        Console.WriteLine($"depois={resposta.Resultado} repetida={resposta.Repetida}");
        return resposta == new Resposta("liberada", true) && await Integro() ? 0 : 38;
    }
}
