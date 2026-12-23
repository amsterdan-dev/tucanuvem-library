using Npgsql;

static class Retorno
{
    sealed class RespostaPerdida : Exception { }

    static async Task<bool> UltimaGravacao(NpgsqlDataSource fonte)
    {
        try
        {
            await Pedidos.Sair(fonte, "caixa", "Lia", "");
            return false;
        }
        catch (PostgresException e) when (e.SqlState == "23514" && e.TableName == "pedido")
        {
            if (e.ConstraintName != "pedido_chave_check")
            {
                Console.WriteLine($"Restrição inesperada={e.TableName}.{e.ConstraintName}");
                return false;
            }
            await using var c = await fonte.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand("SELECT count(*) FROM pedido WHERE turno='caixa'", c);
            int pedidos = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            int recibos = await Dados.Contar(c, "caixa", true);
            string ativas = await Relatorio.Lista(c, "caixa");
            Console.WriteLine($"última=23514 ativas=[{ativas}] recibos={recibos} pedidos={pedidos}");
            return ativas == "Lia, Rui" && recibos == 0 && pedidos == 0;
        }
    }

    static async Task Enviar(NpgsqlDataSource fonte)
    {
        var primeira = await Pedidos.Sair(fonte, "caixa", "Lia", "p1");
        if (primeira != new Resposta("liberada", false))
            throw new InvalidOperationException("Primeira baixa inesperada");
        throw new RespostaPerdida();
    }

    public static async Task<int> Simular(NpgsqlDataSource fonte, string modo)
    {
        await Pedidos.Preparar(fonte, "caixa");
        if (!await UltimaGravacao(fonte)) return 36;
        try
        {
            await Enviar(fonte);
        }
        catch (RespostaPerdida)
        {
            Console.WriteLine("cliente=sem-resposta");
        }
        string chave = modo == "nova" ? "p2" : "p1";
        string pessoa = modo == "troca" ? "Rui" : "Lia";
        var r = await Pedidos.Sair(fonte, "caixa", pessoa, chave);
        await using var c = await fonte.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand("SELECT count(*) FROM pedido WHERE turno='caixa'", c);
        int total = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        Console.WriteLine($"resposta={r.Resultado} repetida={r.Repetida} pedidos={total}");
        if (await Cobertura.Auditar(fonte, "caixa") != 0) return 36;
        return (r.Resultado, r.Repetida, total) switch
        {
            ("inativa", false, 2) => 34,
            ("chave-incompativel", false, 1) => 35,
            ("liberada", true, 1) => 0,
            _ => 36
        };
    }
}
