static partial class Conector
{
    static async Task MontarDestino()
    {
        await using var db = await Abrir();
        const string sql = """
            CREATE TABLE IF NOT EXISTS entradas(evento text PRIMARY KEY, corpo bytea NOT NULL);
            CREATE TABLE IF NOT EXISTS alertas(evento text NOT NULL);
            TRUNCATE entradas, alertas
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        await cmd.ExecuteNonQueryAsync();
    }

    static async Task<bool> Aplicar(string id, byte[] corpo, bool duplicar)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        const string sql = "INSERT INTO entradas VALUES ($1,$2) ON CONFLICT DO NOTHING";
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(corpo);
        int novas = await cmd.ExecuteNonQueryAsync();
        if (novas == 0)
        {
            await using var ler = new NpgsqlCommand("SELECT corpo FROM entradas WHERE evento=$1", db);
            ler.Parameters.AddWithValue(id);
            var anterior = (byte[])(await ler.ExecuteScalarAsync())!;
            if (!anterior.SequenceEqual(corpo)) return false;
        }
        if (novas == 1 || duplicar)
        {
            await using var efeito = new NpgsqlCommand("INSERT INTO alertas VALUES ($1)", db);
            efeito.Parameters.AddWithValue(id);
            await efeito.ExecuteNonQueryAsync();
        }
        await tx.CommitAsync();
        return true;
    }

    static async Task<(long Recebidos, long Aplicados)> Totais()
    {
        await using var db = await Abrir();
        const string sql = "SELECT (SELECT count(*) FROM entradas), (SELECT count(*) FROM alertas)";
        await using var cmd = new NpgsqlCommand(sql, db);
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return (r.GetInt64(0), r.GetInt64(1));
    }

    static async Task Reentregar(bool erro)
    {
        await MontarDestino();
        await using var app = Servidor();
        int visitas = 0;
        Receber(app, async (id, corpo, ctx) =>
        {
            if (!await Aplicar(id, corpo, erro)) { ctx.Response.StatusCode = 409; return; }
            if (Interlocked.Increment(ref visitas) == 1) { ctx.Abort(); return; }
            ctx.Response.StatusCode = 204;
        });
        using var http = await Cliente(app);
        byte[] aviso = "{\"operacao\":7,\"pronto\":true}"u8.ToArray();
        HttpRequestMessage Tentar(byte[] corpo) =>
            Mensagem("evento7", DateTimeOffset.UtcNow.ToUnixTimeSeconds(), corpo);
        try
        {
            using var inesperada = await http.SendAsync(Tentar(aviso));
            throw new Exception("resposta não perdida");
        }
        catch (HttpRequestException) when (visitas == 1) {}
        if (await Totais() != (1, 1)) throw new Exception("primeiro efeito");
        async Task ConferirVinculo()
        {
            await using var db = await Abrir();
            const string sql = "SELECT e.corpo FROM entradas e JOIN alertas a USING(evento) WHERE evento='evento7'";
            await using var cmd = new NpgsqlCommand(sql, db);
            if (await cmd.ExecuteScalarAsync() is not byte[] gravado || !gravado.SequenceEqual(aviso))
                throw new Exception("alerta sem o evento original");
        }
        await ConferirVinculo();
        await Task.Delay(100);
        using var segunda = await http.SendAsync(Tentar(aviso));
        using var trocada = await http.SendAsync(Tentar("{}"u8.ToArray()));
        var totais = await Totais();
        Console.WriteLine($"visitas={visitas} (eventos, alertas)={totais}");
        if ((int)segunda.StatusCode != 204 || (int)trocada.StatusCode != 409 || visitas != 2)
            throw new Exception("confirmação");
        Exigir(totais == (1, 1), "aviso aplicado duas vezes");
        await ConferirVinculo();
    }

    public static Task Aula13(bool erro, string[] args) => Reentregar(erro);
}
