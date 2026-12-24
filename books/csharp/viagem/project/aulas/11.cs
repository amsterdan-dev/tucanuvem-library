using Grpc.Core;

static partial class Viagem
{
    static WebApplication HotelEmEspera()
    {
        var app = Servidor();
        app.MapPut("/quartos/{id}", () => Results.Accepted());
        app.MapDelete("/quartos/{id}", () => Results.Accepted());
        return app;
    }

    static void ConferirId(string id)
    {
        if (string.IsNullOrEmpty(id) || !id.All(char.IsAsciiLetterOrDigit))
            throw new ArgumentException("use uma chave alfanumérica ASCII", nameof(id));
    }

    static async Task<string> Avancar(HttpClient hotel, string terminal, string id, bool erro = false,
                                      Func<StatusCode, Task>? semResposta = null)
    {
        ConferirId(id);
        await Iniciar("central", id, "hospedar");
        string de = await Estado("central", id);
        string para;
        switch (de)
        {
            case "hospedar":
                using (var r = await hotel.PutAsync("/quartos/" + id, null))
                {
                    if ((int)r.StatusCode == 409) para = "recusada";
                    else
                    {
                        r.EnsureSuccessStatusCode();
                        if ((int)r.StatusCode is not (200 or 201)) return await Estado("central",id);
                        para = "cobrar";
                    }
                }
                break;
            case "cobrar":
                await Iniciar("caixa", id, "pago");
                if (await Estado("caixa", id) != "pago") return await Estado("central", id);
                para = erro ? "confirmada" : "embarcar";
                break;
            case "embarcar":
                try
                {
                    var resposta = await Pedir(terminal, id);
                    para = resposta.Aceita ? "confirmada" : "estornar";
                }
                catch (RpcException ex) when (ex.StatusCode is StatusCode.Unavailable
                                                   or StatusCode.DeadlineExceeded)
                {
                    if (semResposta is not null) await semResposta(ex.StatusCode);
                    return await Estado("central", id);
                }
                break;
            default: return de;
        }
        await Mudar("central", id, de, para);
        return await Estado("central", id);
    }

    public static async Task Aula11(bool erro, string[] args)
    {
        await Preparar();
        await using var h = Hotel();
        using var hotel = await Cliente(h);
        await using var linha = await Terminal();
        List<string> passos = [];
        for (int i = 0; i < 4; i++)
        {
            passos.Add(await Avancar(hotel, linha.Urls.Single(), "V7", erro));
            if (await Estado("central", "V7") != passos[^1])
                throw new Exception("etapa só na resposta");
        }
        try
        {
            await Avancar(hotel, linha.Urls.Single(), "V7?extra");
            throw new Exception("aceitou uma chave ambígua");
        }
        catch (ArgumentException ex) when (ex.ParamName == "id") {}
        if (await Estado("central","V7?extra") != "ausente" ||
            await Estado("hotel","V7") != "reservado" || await Estado("caixa","V7") != "pago")
            throw new Exception("chaves misturadas");
        if (await Avancar(hotel, linha.Urls.Single(), "lotado") != "recusada" ||
            await Estado("central","lotado") != "recusada" ||
            await Avancar(hotel, linha.Urls.Single(), "lotado") != "recusada" ||
            await Estado("hotel","lotado") != "ausente" || await Estado("caixa","lotado") != "ausente" ||
            await Estado("onibus","lotado") != "ausente") throw new Exception("avançou sem quarto");
        await using var fila = HotelEmEspera();
        using var espera = await Cliente(fila);
        if (await Avancar(espera, linha.Urls.Single(), "V11") != "hospedar" ||
            await Estado("central","V11") != "hospedar" || await Estado("caixa","V11") != "ausente")
            throw new Exception("cobrança antes de confirmar o quarto");
        foreach (var (id, registro, proximo) in new[] {
            ("V8", "pago", "embarcar"), ("V9", "estornado", "cobrar") })
        {
            await Avancar(hotel, linha.Urls.Single(), id);
            await Iniciar("caixa", id, registro);
            if (await Avancar(hotel, linha.Urls.Single(), id) != proximo ||
                await Estado("caixa", id) != registro || await Estado("onibus", id) != "ausente")
                throw new Exception("pagamento não conferido");
        }
        await using var corte = await Terminal(interromper: true);
        var terminal = linha.Urls.Single();
        await Avancar(hotel, terminal, "V10");
        await Avancar(hotel, terminal, "V10");
        string? colega = null;
        var retomada = await Avancar(hotel, corte.Urls.Single(), "V10",
            semResposta: async _ => { colega = await Avancar(hotel, terminal, "V10"); });
        Console.WriteLine($"emissão em paralelo={colega}/{retomada}");
        if (colega != "confirmada" || retomada != colega || await Estado("central","V10") != colega ||
            await Estado("onibus","V10") != "emitida") throw new Exception("etapa antiga após a emissão");
        Console.WriteLine(string.Join(" → ", passos));
        if (erro && (!passos.SequenceEqual(["cobrar", "confirmada", "confirmada", "confirmada"]) ||
                     await Estado("onibus","V7") != "ausente"))
            throw new Exception("controle da etapa omitida");
        Exigir(passos.SequenceEqual(["cobrar", "embarcar", "confirmada", "confirmada"]) &&
            await Estado("onibus", "V7") == "emitida", "etapa esquecida");
    }
}
