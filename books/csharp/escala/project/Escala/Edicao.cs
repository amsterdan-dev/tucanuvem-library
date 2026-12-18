using Npgsql;

static class Edicao
{
    static async Task<(int Fim, long Versao)> Ler(NpgsqlConnection c)
    {
        await using var cmd = new NpgsqlCommand("""
            SELECT fim,versao FROM presenca WHERE turno='mesa' AND pessoa='Lia'
            """, c);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) throw new InvalidOperationException("Falta Lia");
        return (r.GetInt32(0), r.GetInt64(1));
    }

    static async Task<int> Alterar(NpgsqlConnection c, int fim, long lida, bool conferir)
    {
        await using var cmd = new NpgsqlCommand("""
            UPDATE presenca SET fim=$1
            WHERE turno='mesa' AND pessoa='Lia' AND (NOT $2 OR versao=$3)
            """, c);
        cmd.Parameters.AddWithValue(fim);
        cmd.Parameters.AddWithValue(conferir);
        cmd.Parameters.AddWithValue(lida);
        return await cmd.ExecuteNonQueryAsync();
    }

    public static async Task<int> Editar(NpgsqlDataSource fonte, bool conferir)
    {
        await using var a = await fonte.OpenConnectionAsync();
        await using var b = await fonte.OpenConnectionAsync();
        await Turnos.Migrar(a, "versao.sql");
        await Dados.Preparar(a, "mesa");
        var x = await Ler(a);
        var y = await Ler(b);
        if (x != y || x.Fim != 18) return 27;
        int linhasA = await Alterar(a, x.Fim - 1, x.Versao, conferir);
        int linhasB = await Alterar(b, y.Fim - 2, y.Versao, conferir);
        var atual = await Ler(b);
        Console.WriteLine($"A={linhasA} B={linhasB} fim={atual.Fim} mudou={atual.Versao != y.Versao}");
        return (linhasA, linhasB, atual.Fim, atual.Versao != y.Versao) switch
        {
            (1, 1, 16, true) => 26,
            (1, 0, 17, true) => 0,
            _ => 27
        };
    }
}
