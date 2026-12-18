using System.Data;
using Npgsql;

record Resposta(string Resultado, bool Repetida);

static class Pedidos
{
    public static async Task Preparar(NpgsqlDataSource fonte, string turno)
    {
        await using var c = await fonte.OpenConnectionAsync();
        await Turnos.Migrar(c, "pedidos.sql");
        await Dados.Gravar(c, "DELETE FROM pedido WHERE turno=$1", turno);
        await Dados.Preparar(c, turno);
    }

    public static async Task<Resposta> Sair(NpgsqlDataSource fonte, string turno,
        string pessoa, string chave)
    {
        await using var c = await fonte.OpenConnectionAsync();
        await using var tx = await c.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        await Dados.Gravar(c, "SET LOCAL lock_timeout='2s'");
        await Fila.Travar(c, turno);
        var anterior = await Consultar(c, turno, chave);
        if (anterior is not null)
        {
            await tx.CommitAsync();
            return anterior.Value.Pessoa == pessoa
                ? new Resposta(anterior.Value.Resultado, true)
                : new Resposta("chave-incompativel", false);
        }

        await using var cmd = new NpgsqlCommand(
            "SELECT ativa FROM presenca WHERE turno=$1 AND pessoa=$2", c);
        cmd.Parameters.AddWithValue(turno);
        cmd.Parameters.AddWithValue(pessoa);
        string resultado = await cmd.ExecuteScalarAsync() switch
        {
            null => "ausente",
            false => "inativa",
            _ => await Dados.Contar(c, turno) > 1 ? "liberada" : "sem-cobertura"
        };
        if (resultado == "liberada")
            await Saida.Registrar(c, turno, pessoa);

        await Dados.Gravar(c, """
            INSERT INTO pedido(turno,chave,pessoa,resultado) VALUES ($1,$2,$3,$4)
            """, turno, chave, pessoa, resultado);
        await tx.CommitAsync();
        return new Resposta(resultado, false);
    }

    static async Task<(string Pessoa, string Resultado)?> Consultar(
        NpgsqlConnection c, string turno, string chave)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT pessoa,resultado FROM pedido WHERE turno=$1 AND chave=$2", c);
        cmd.Parameters.AddWithValue(turno);
        cmd.Parameters.AddWithValue(chave);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? (r.GetString(0), r.GetString(1)) : null;
    }
}
