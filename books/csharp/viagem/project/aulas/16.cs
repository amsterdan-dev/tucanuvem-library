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
                await Compensar(parceiro, "V7", true);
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
        await Avancar(hotel, primeira, "V7");
        await Avancar(hotel, primeira, "V7");
        await linha.StopAsync();
        var pendente = await Avancar(hotel, primeira, "V7");
        string a = await Quadro();
        await using var nova = await Terminal(true);
        string destino = nova.Urls.Single();
        string endereco = hotel.BaseAddress!.AbsoluteUri;
        int falha = await Processo("retomar", endereco, destino);
        string b = await Quadro();
        int retorno = await Processo(erro ? "pular" : "terminar", endereco, destino);
        string c = await Quadro();
        Exigir(pendente == "embarcar" && falha == 27 && retorno == 0 &&
               a == "reservado/ausente/pago/embarcar" &&
               b == "reservado/recusada/pago/estornar" &&
               c == "livre/recusada/estornado/cancelada", "cancelamento falso");
    }
}
