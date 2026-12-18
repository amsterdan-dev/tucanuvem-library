using Npgsql;

static class Janelas
{
    public static async Task<int> Observar(NpgsqlDataSource fonte, string modo)
    {
        const string turno = "leitura";
        await using var a = await fonte.OpenConnectionAsync();
        await using var b = await fonte.OpenConnectionAsync();
        if (a.ProcessID == b.ProcessID) return 17;
        await Dados.Preparar(a, turno);
        await using var tx = await a.BeginTransactionAsync();
        await Saida.Registrar(a, turno, "Lia");
        int autora = await Dados.Contar(a, turno);
        int vizinha = await Dados.Contar(b, turno);
        if (modo == "desfazer") await tx.RollbackAsync();
        else await tx.CommitAsync();
        int final = await Dados.Contar(b, turno);
        int recibos = await Dados.Contar(b, turno, true);
        Console.WriteLine($"sessões={a.ProcessID},{b.ProcessID}");
        Console.WriteLine($"A={autora} B_antes={vizinha} B_depois={final} recibos={recibos}");
        if (autora != 1 || vizinha != 2) return 17;
        if (modo == "prever" && autora != vizinha) return 16;
        return (final, recibos) == (modo == "desfazer" ? (2, 0) : (1, 1)) ? 0 : 17;
    }
}
