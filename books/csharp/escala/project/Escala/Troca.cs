using Npgsql;

static class Troca
{
    record Pedido(string Pessoa, string De, string Para);

    static async Task<string> Mover(NpgsqlConnection c, Pedido p, bool ordenar,
        Task inicio, TaskCompletionSource? pronta = null)
    {
        string[] nomes = [p.De, p.Para];
        if (ordenar) Array.Sort(nomes, StringComparer.Ordinal);
        await using var tx = await c.BeginTransactionAsync();
        try
        {
            await Fila.Travar(c, nomes[0]);
            pronta?.TrySetResult();
            await inicio.WaitAsync(TimeSpan.FromSeconds(4));
            await Fila.Travar(c, nomes[1]);
            if (await Dados.Contar(c, p.De) < 2)
                throw new InvalidOperationException("Sem cobertura");
            int n = await Dados.Gravar(c, """
                UPDATE presenca SET turno=$1 WHERE pessoa=$2 AND turno=$3 AND ativa
                """, p.Para, p.Pessoa, p.De);
            if (n != 1) throw new InvalidOperationException("Presença ausente");
            await tx.CommitAsync();
            return "ok";
        }
        catch (PostgresException e) when (e.SqlState == "40P01")
        {
            await tx.RollbackAsync();
            return e.SqlState;
        }
    }

    public static async Task<int> Disputar(NpgsqlDataSource fonte, bool ordenar)
    {
        await using var a = await fonte.OpenConnectionAsync();
        await using var b = await fonte.OpenConnectionAsync();
        await Dados.Preparar(a, "norte");
        await Dados.Preparar(a, "sul");
        await Dados.Gravar(a, "UPDATE presenca SET pessoa='Ivo' WHERE turno='norte' AND pessoa='Rui'");
        await Dados.Gravar(a, "UPDATE presenca SET pessoa='Bia' WHERE turno='sul' AND pessoa='Lia'");
        var lia = new Pedido("Lia", "norte", "sul");
        var rui = new Pedido("Rui", "sul", "norte");
        var sinalA = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sinalB = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task inicio = ordenar ? Task.CompletedTask : Task.WhenAll(sinalA.Task, sinalB.Task);
        string[] saidas = await Task.WhenAll(
            Mover(a, lia, ordenar, inicio, sinalA),
            Mover(b, rui, ordenar, inicio, sinalB));

        int abortadas = saidas.Count(s => s == "40P01");
        Console.WriteLine($"impasses={abortadas} confirmadas={2 - abortadas}");
        if (abortadas == 1)
        {
            var pendente = saidas[0] == "40P01" ? lia : rui;
            if (await Mover(a, pendente, true, Task.CompletedTask) != "ok") return 31;
        }
        string norte = await Relatorio.Lista(a, "norte");
        string sul = await Relatorio.Lista(a, "sul");
        Console.WriteLine($"norte=[{norte}] sul=[{sul}]");
        if (norte != "Ivo, Rui" || sul != "Bia, Lia") return 31;
        return abortadas switch { 1 => 30, 0 => 0, _ => 31 };
    }
}
