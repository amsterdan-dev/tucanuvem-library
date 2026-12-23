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

    static async Task<bool> CriarFechado(NpgsqlConnection a, NpgsqlConnection b)
    {
        // A ainda não publicou o novo turno. B deve recusar o lote inteiro.
        await using var ta = await a.BeginTransactionAsync();
        await Dados.Gravar(a, "INSERT INTO turno VALUES ('ensaio-novo',false)");
        await Travar(a, "manha");
        await using var tb = await b.BeginTransactionAsync();
        await Dados.Gravar(b, "SET LOCAL lock_timeout='2s'");
        try
        {
            await Dados.Gravar(b, """
                INSERT INTO presenca(turno,pessoa)
                VALUES ('ensaio-novo','Eva'),('manha','Eva')
                """);
            return false;
        }
        catch (PostgresException e) when (e.SqlState is "23503" or "55P03")
        {
            Console.WriteLine($"criação={e.SqlState} regra={e.ConstraintName}");
            return e.SqlState == "23503" && e.ConstraintName == "turno_ausente";
        }
        finally
        {
            await tb.RollbackAsync();
            await ta.RollbackAsync();
        }
    }

    static async Task<bool> Fechar(NpgsqlConnection a, NpgsqlConnection b,
        NpgsqlConnection fiscal, bool confirmar)
    {
        const string nome = "ensaio-fechamento";
        await Dados.Gravar(a, """
            INSERT INTO turno(nome) VALUES ($1)
            ON CONFLICT (nome) DO UPDATE SET aberto=true
            """, nome);
        await Dados.Gravar(a, "DELETE FROM presenca WHERE turno=$1 AND pessoa='Eva'", nome);
        await using var tx = await a.BeginTransactionAsync();
        await Dados.Gravar(a, "UPDATE turno SET aberto=false WHERE nome=$1", nome);
        var entrada = Dados.Gravar(b, "INSERT INTO presenca(turno,pessoa) VALUES ($1,'Eva')", nome);
        bool esperando = false;
        var prazo = Stopwatch.StartNew();
        while (!entrada.IsCompleted && prazo.Elapsed < TimeSpan.FromSeconds(3))
        {
            if (await Espera(fiscal, a.ProcessID, b.ProcessID))
            {
                esperando = true;
                break;
            }
            await Task.Delay(20);
        }
        if (confirmar) await tx.CommitAsync();
        else await tx.RollbackAsync();
        bool recusada = false;
        try { await entrada; }
        catch (PostgresException e) when (e.SqlState == "23514" && e.ConstraintName == "turno_aberto")
        {
            recusada = true;
        }
        int inscritas = await Dados.Contar(fiscal, nome);
        Console.WriteLine($"esperou={esperando} fechou={confirmar} inscritas={inscritas}");
        await Dados.Gravar(a, "DELETE FROM presenca WHERE turno=$1 AND pessoa='Eva'", nome);
        await Dados.Gravar(a, "DELETE FROM turno WHERE nome=$1", nome);
        return esperando && recusada == confirmar && inscritas == (confirmar ? 0 : 1);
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
        if (correta && (!await CriarFechado(a, b) ||
                        !await Fechar(a, b, fiscal, true) ||
                        !await Fechar(a, b, fiscal, false))) return 29;
        return (vista, resultado, real) switch
        {
            (false, "viu-2", 1) => 28,
            (true, "55P03", 1) => 0,
            _ => 29
        };
    }
}
