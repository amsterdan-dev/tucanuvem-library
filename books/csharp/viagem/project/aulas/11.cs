using Grpc.Core;

static partial class Viagem
{
    static async Task<string> Avancar(HttpClient hotel, string terminal, string id, bool erro = false,
                                      Action<StatusCode>? semResposta = null)
    {
        await Iniciar("central", id, "hospedar");
        string de = await Estado("central", id);
        string para;
        switch (de)
        {
            case "hospedar":
                using (var r = await hotel.PutAsync("/quartos/" + id, null))
                {
                    if ((int)r.StatusCode == 409) para = "recusada";
                    else { r.EnsureSuccessStatusCode(); para = "cobrar"; }
                }
                break;
            case "cobrar":
                await Iniciar("caixa", id, "pago");
                if (await Estado("caixa", id) != "pago") return de;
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
                    semResposta?.Invoke(ex.StatusCode);
                    return de;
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
        foreach (var (id, registro, proximo) in new[] {
            ("V8", "pago", "embarcar"), ("V9", "estornado", "cobrar") })
        {
            await Avancar(hotel, linha.Urls.Single(), id);
            await Iniciar("caixa", id, registro);
            if (await Avancar(hotel, linha.Urls.Single(), id) != proximo ||
                await Estado("caixa", id) != registro || await Estado("onibus", id) != "ausente")
                throw new Exception("pagamento não conferido");
        }
        Console.WriteLine(string.Join(" → ", passos));
        Exigir(passos.SequenceEqual(["cobrar", "embarcar", "confirmada", "confirmada"]) &&
            await Estado("onibus", "V7") == "emitida", "etapa esquecida");
    }
}
