static partial class Conector
{
    static async Task<byte[]?> AvisoPendente(int id)
    {
        await using var db = await Abrir();
        const string sql = """
            SELECT corpo_aviso FROM pedidos WHERE id=$1 AND progresso=100
                AND resultado IS NOT NULL AND NOT avisado
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(id);
        return await cmd.ExecuteScalarAsync() as byte[];
    }

    static async Task<bool> Despachar(int id, HttpClient cliente, bool trocar)
    {
        // Libere a conexão antes de esperar a rede. O destino também consulta o banco.
        if (await AvisoPendente(id) is not byte[] corpo) return false;
        string evento = trocar ? Guid.NewGuid().ToString("N") : $"pronto{id}";
        using var envio = Mensagem(evento, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), corpo);
        using var resposta = await cliente.SendAsync(envio);
        if (resposta.StatusCode != HttpStatusCode.NoContent) throw new Exception($"destino sem confirmação, HTTP {(int)resposta.StatusCode}");
        await using var db = await Abrir();
        await using var marcar = new NpgsqlCommand("UPDATE pedidos SET avisado=true WHERE id=$1", db);
        marcar.Parameters.AddWithValue(id);
        await marcar.ExecuteNonQueryAsync();
        return true;
    }

    public static async Task Aula16(bool erro, string[] args)
    {
        await Preparar();
        await MontarDestino();
        await using var emissor = Servidor();
        Portal(emissor, false);
        Solicitar(emissor);
        Acompanhar(emissor);
        using var loja = await Cliente(emissor);
        await using var destino = Servidor();
        int visitas = 0;
        Receber(destino, async (id, corpo, ctx) =>
        {
            if (!await Aplicar(id, corpo, false)) { ctx.Response.StatusCode = 409; return; }
            if (Interlocked.Increment(ref visitas) == 1) { ctx.Abort(); return; }
            ctx.Response.StatusCode = 204;
        });
        using var entrega = await Cliente(destino);
        loja.DefaultRequestHeaders.Add("Idempotency-Key", "encerramento");
        using var resposta = await loja.PostAsJsonAsync("/exportacoes", new Pedido(7));
        if (resposta.StatusCode != HttpStatusCode.Accepted)
            throw new Exception($"primeiro pedido recusado com HTTP {(int)resposta.StatusCode}");
        int id = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        int geracao = (await Assumir(id, DateTime.UtcNow))!.Value;
        if (await Despachar(id, entrega, erro) || !await Avancar(id, 50, geracao)
            || await Despachar(id, entrega, erro) || !await Avancar(id, 100, geracao)) throw new Exception("preparação");
        try
        {
            await Despachar(id, entrega, erro);
            throw new Exception("faltou interromper");
        }
        catch (HttpRequestException) when (visitas == 1) {}
        if (await Totais() != (1, 1) || await AvisoPendente(id) is null) throw new Exception("primeira entrega");
        await ConferirPares(emissor.Urls.Single());
        using var repetir = await loja.PostAsJsonAsync("/exportacoes", new Pedido(7));
        if (repetir.StatusCode != HttpStatusCode.Accepted)
            throw new Exception($"repetição recusada com HTTP {(int)repetir.StatusCode}");
        string csv = await loja.GetStringAsync($"/resultados/{id}");
        var reenvio = await repetir.Content.ReadFromJsonAsync<JsonElement>();
        if (resposta.Headers.Location?.OriginalString != $"/operacoes/{id}" ||
            reenvio.GetProperty("id").GetInt32() != id ||
            repetir.Headers.Location != resposta.Headers.Location || csv != "1,500\n3,210\n4,80")
            throw new Exception("recibo ou linhas");
        if (!await Despachar(id, entrega, erro) || await Despachar(id, entrega, erro))
            throw new Exception("confirmação");
        var final = await Totais();
        Console.WriteLine($"visitas={visitas} eventos={final.Recebidos} alertas={final.Aplicados}");
        Exigir(visitas == 2 && final == (1, 1), "reenvio perdeu a identidade");
        await using var db = await Abrir();
        const string sql = """
            SELECT e.corpo FROM entradas e JOIN alertas a USING(evento)
            JOIN pedidos p ON e.evento='pronto' || p.id::text
            WHERE p.id=$1 AND p.progresso=100 AND p.avisado AND e.corpo=p.corpo_aviso
                AND p.parceiro='padaria' AND p.chave='encerramento' AND p.caixa=7
                AND (SELECT count(*) FROM pedidos)=1
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(id);
        if (await cmd.ExecuteScalarAsync() is not byte[] bytes) throw new Exception("alerta sem pedido");
        using var documento = JsonDocument.Parse(bytes);
        var aviso = documento.RootElement;
        if (aviso.GetProperty("operacao").GetInt32() != id || !aviso.GetProperty("pronto").GetBoolean())
            throw new Exception("conteúdo do alerta");
    }
}
