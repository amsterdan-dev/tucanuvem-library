using System.Data;
using Npgsql;

static class Relatorio
{
    public static async Task<string> Lista(NpgsqlConnection c, string turno)
    {
        await using var cmd = new NpgsqlCommand("""
            SELECT coalesce(string_agg(pessoa, ', ' ORDER BY pessoa), '')
            FROM presenca WHERE turno=$1 AND ativa
            """, c);
        cmd.Parameters.AddWithValue(turno);
        return (string)(await cmd.ExecuteScalarAsync())!;
    }

    public static async Task<int> Emitir(NpgsqlDataSource fonte, bool fixo)
    {
        const string turno = "sala";
        await using var leitor = await fonte.OpenConnectionAsync();
        await using var caixa = await fonte.OpenConnectionAsync();
        await Dados.Preparar(caixa, turno);
        var nivel = fixo ? IsolationLevel.RepeatableRead : IsolationLevel.ReadCommitted;
        await using var tela = await leitor.BeginTransactionAsync(nivel);
        await Dados.Gravar(leitor, "SET TRANSACTION READ ONLY");
        int cabecalho = await Dados.Contar(leitor, turno);

        await using (var tx = await caixa.BeginTransactionAsync())
        {
            await Saida.Registrar(caixa, turno, "Lia");
            await tx.CommitAsync();
        }

        string nomes = await Lista(leitor, turno);
        await tela.CommitAsync();
        string agora = await Lista(leitor, turno);
        Console.WriteLine($"cabeçalho={cabecalho} lista=[{nomes}] agora=[{agora}]");
        return (cabecalho, nomes, agora) switch
        {
            (2, "Rui", "Rui") => 24,
            (2, "Lia, Rui", "Rui") => 0,
            _ => 25
        };
    }
}
