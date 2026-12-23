using Npgsql;

static class Turnos
{
    public static async Task Migrar(NpgsqlConnection c, string arquivo)
    {
        string sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, arquivo));
        await using var tx = await c.BeginTransactionAsync();
        await Dados.Gravar(c, sql);
        await tx.CommitAsync();
    }

    public static async Task<int> Inscrever(NpgsqlDataSource fonte, string modo)
    {
        await using var c = await fonte.OpenConnectionAsync();
        await Migrar(c, "turnos.sql");
        await Dados.Gravar(c, "DELETE FROM presenca WHERE turno='noite' AND pessoa='Bia'");
        await Dados.Gravar(c, "UPDATE turno SET aberto = ($1 = 'aberto') WHERE nome='noite'", modo);
        string turno = modo == "ausente" ? "fantasma" : "noite";
        string? estado = null, regra = null;
        try
        {
            await Dados.Gravar(c, "INSERT INTO presenca (turno,pessoa) VALUES ($1,'Bia')", turno);
        }
        catch (PostgresException e) when (e.SqlState is "23503" or "23514")
        {
            estado = e.SqlState;
            regra = e.ConstraintName;
            Console.WriteLine($"recusa={e.SqlState} regra={regra}");
        }
        await Dados.Gravar(c, "UPDATE turno SET aberto=false WHERE nome='noite'");
        int total = await Dados.Contar(c, "noite");
        Console.WriteLine($"noite={total}");
        return (modo, estado, regra, total) switch
        {
            ("ausente", "23503", "turno_ausente", 0) => 21,
            ("fechado", "23514", "turno_aberto", 0) => 22,
            ("aberto", null, null, 1) => 0,
            _ => 23
        };
    }
}
