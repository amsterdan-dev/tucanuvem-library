using System.Diagnostics;
using Npgsql;

static class Fila
{
    public static async Task Travar(NpgsqlConnection c, string turno)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT nome FROM turno WHERE nome=$1 FOR UPDATE", c);
        cmd.Parameters.AddWithValue(turno);
        if (await cmd.ExecuteScalarAsync() is null)
            throw new InvalidOperationException("Turno ausente");
    }

    static async Task<bool> Espera(NpgsqlConnection fiscal, int a, int b)
    {
        await using var cmd = new NpgsqlCommand("SELECT $1 = ANY(pg_blocking_pids($2))", fiscal);
        cmd.Parameters.AddWithValue(a);
        cmd.Parameters.AddWithValue(b);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    public static async Task<int> Observar(NpgsqlDataSource fonte, bool correta)
    {
        await using var a = await fonte.OpenConnectionAsync();
        await using var b = await fonte.OpenConnectionAsync();
        await using var fiscal = await fonte.OpenConnectionAsync();
        await Dados.Preparar(a, "norte");
        await using var ta = await a.BeginTransactionAsync();
        await Travar(a, correta ? "norte" : "sul");
        await Saida.Registrar(a, "norte", "Lia");
        bool vista = false;
        string resultado = "passou";
        await using (var tb = await b.BeginTransactionAsync())
        {
            await Dados.Gravar(b, "SET LOCAL lock_timeout='2s'");
            var pedido = Travar(b, "norte");
            var relogio = Stopwatch.StartNew();
            while (!pedido.IsCompleted && relogio.ElapsedMilliseconds < 1500)
            {
                if (await Espera(fiscal, a.ProcessID, b.ProcessID))
                {
                    vista = true;
                    break;
                }
                await Task.Delay(20);
            }
            try
            {
                await pedido;
                resultado = $"viu-{await Dados.Contar(b, "norte")}";
            }
            catch (PostgresException e) when (e.SqlState == "55P03")
            {
                resultado = e.SqlState;
            }
            await tb.RollbackAsync();
        }
        await ta.CommitAsync();
        await using var nova = await b.BeginTransactionAsync();
        await Travar(b, "norte");
        int real = await Dados.Contar(b, "norte");
        await nova.CommitAsync();
        Console.WriteLine($"bloqueada={vista} B={resultado} releitura={real}");
        return (vista, resultado, real) switch
        {
            (false, "viu-2", 1) => 28,
            (true, "55P03", 1) => 0,
            _ => 29
        };
    }
}
