static partial class Viagem
{
    static async Task<string> Quadro()
    {
        var partes = new List<string>();
        foreach (string nome in Donos) partes.Add(await Estado(nome, "V7"));
        string quadro = string.Join("/", partes);
        Console.WriteLine(quadro);
        return quadro;
    }

    public static async Task Aula16(bool erro, string[] args)
    {
        if (args.Length == 3)
        {
            using var parceiro = new HttpClient { BaseAddress = new Uri(args[1]) };
            if (args[0] == "retomar")
            {
                if (await Avancar(parceiro, args[2], "V7") != "estornar") throw new Exception("recusa");
                bool indisponivel = false;
                if (await Compensar(parceiro, "V7", true, semCaixa: () =>
                    { indisponivel = true; return Task.CompletedTask; }) != "estornar"
                    || !indisponivel) throw new Exception("estorno não tentou o caixa");
                Environment.Exit(27);
            }
            for (int i = 0; i < 3; i++)
                await Compensar(parceiro, "V7", args[0] == "pular", args[0] == "pular");
            return;
        }
        await Preparar();
        await using var h = Hotel();
        using var hotel = await Cliente(h);
        await using var linha = await Terminal();
        string primeira = linha.Urls.Single();
        await using (var corte = await Terminal(interromper: true))
        {
            Grpc.Core.StatusCode? falhaV8 = null;
            for (int i = 0; i < 3; i++)
                await Avancar(hotel, corte.Urls.Single(), "V8", semResposta: codigo =>
                    { falhaV8 = codigo; return Task.CompletedTask; });
            Console.WriteLine($"emissão de V8 sem resposta={falhaV8}");
            if (falhaV8 != Grpc.Core.StatusCode.Unavailable ||
                await Estado("central", "V8") != "embarcar" ||
                await Estado("onibus", "V8") != "emitida") throw new Exception("emissão incerta");
        }
        await Avancar(hotel, primeira, "V7");
        await Avancar(hotel, primeira, "V7");
        await linha.StopAsync();
        Grpc.Core.StatusCode? motivo = null;
        var pendente = await Avancar(hotel, primeira, "V7", semResposta: codigo =>
            { motivo = codigo; return Task.CompletedTask; });
        if (motivo is not (Grpc.Core.StatusCode.Unavailable or Grpc.Core.StatusCode.DeadlineExceeded))
            throw new Exception("sem prova da interrupção");
        Console.WriteLine($"chamada sem resposta={motivo}");
        string a = await Quadro();
        await using var nova = await Terminal(true);
        string destino = nova.Urls.Single();
        if (await Avancar(hotel, destino, "V8") != "confirmada" ||
            await Estado("central", "V8") != "confirmada" ||
            await Estado("hotel", "V8") != "reservado" || await Estado("onibus", "V8") != "emitida" ||
            await Estado("caixa", "V8") != "pago") throw new Exception("perdeu a emissão");
        Console.WriteLine("V8 confirmada pelo recibo anterior");
        string endereco = hotel.BaseAddress!.AbsoluteUri;
        int falha = await Processo("retomar", endereco, destino);
        string b = await Quadro();
        int retorno = await Processo(erro ? "pular" : "terminar", endereco, destino);
        string c = await Quadro();
        if (pendente != "embarcar" || falha != 27 || retorno != 0 ||
            a != "reservado/ausente/pago/embarcar" || b != "reservado/recusada/pago/estornar" ||
            (erro && c != "livre/recusada/pago/cancelada"))
            throw new Exception("controle do plantão");
        Exigir(c == "livre/recusada/estornado/cancelada", "cancelamento falso");
    }
}
