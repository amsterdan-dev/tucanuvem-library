static partial class Conector
{
    static async Task<bool> Despachar(int id, HttpClient cliente, bool trocar)
    {
        await using var db = await Abrir();
        const string sql = """
            SELECT id FROM pedidos WHERE id=$1 AND progresso=100
                AND resultado IS NOT NULL AND NOT avisado
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(id);
        if (await cmd.ExecuteScalarAsync() is null) return false;
        string evento = trocar ? Guid.NewGuid().ToString("N") : $"pronto{id}";
        byte[] corpo = JsonSerializer.SerializeToUtf8Bytes(new { operacao = id, pronto = true });
        using var envio = Mensagem(evento, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), corpo);
        using var resposta = await cliente.SendAsync(envio);
        resposta.EnsureSuccessStatusCode();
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
        int id = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        int geracao = (await Assumir(id, DateTime.UtcNow))!.Value;
        if (await Despachar(id, entrega, erro) || !await Avancar(id, 50, geracao)
            || !await Avancar(id, 100, geracao)) throw new Exception("preparação");
        try
        {
            await Despachar(id, entrega, erro);
            throw new Exception("faltou interromper");
        }
        catch (HttpRequestException) when (visitas == 1) {}
        if (await Totais() != (1, 1)) throw new Exception("primeira entrega");
        await ConferirPares(emissor.Urls.Single());
        using var repetir = await loja.PostAsJsonAsync("/exportacoes", new Pedido(7));
        string csv = await loja.GetStringAsync($"/resultados/{id}");
        if (repetir.Headers.Location != resposta.Headers.Location || csv != "1,500\n3,210\n4,80")
            throw new Exception("recibo ou linhas");
        if (!await Despachar(id, entrega, erro) || await Despachar(id, entrega, erro))
            throw new Exception("confirmação");
        var final = await Totais();
        Console.WriteLine($"visitas={visitas} eventos={final.Recebidos} alertas={final.Aplicados}");
        Exigir(visitas == 2 && final == (1, 1), "reenvio perdeu a identidade");
    }
}
