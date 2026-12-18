sealed class Painel(HttpClient origem, int calculos, Func<CancellationToken, Task> aposAdmissao)
    : IDisposable
{
    readonly Portaria rede = new(2);
    readonly SemaphoreSlim cpu = new(calculos, calculos);

    async Task<Oferta> Consultar(string loja, CancellationToken ct)
    {
        Oferta? oferta = null;
        await rede.Usar(async () => oferta = await Cotacao.Ler(origem, loja, ct), ct);
        return oferta!;
    }

    public async Task<IResult> Atender(CancellationToken ct)
    {
        var ofertas = await Task.WhenAll(Cotacao.Lojas.Select(l => Consultar(l, ct)));
        if (Cotacao.Escolher(ofertas) != 0) return Results.StatusCode(502);
        if (!await cpu.WaitAsync(0, ct)) return Results.StatusCode(503);
        try
        {
            await aposAdmissao(ct);
            ct.ThrowIfCancellationRequested();
            var lote = Pacotes.Contar(2, 0, 2);
            return Results.Ok(new Boletim(ofertas.Min(o => o.Total), lote));
        }
        finally { cpu.Release(); }
    }

    public bool Conferir()
    {
        Console.WriteLine($"rede={rede.Livres} cálculo={cpu.CurrentCount}");
        return rede.Livres == 2 && cpu.CurrentCount == calculos;
    }

    public void Dispose()
    {
        cpu.Dispose();
        rede.Dispose();
    }

    public static Task<int> ComLojas(Func<HttpClient, Task<int>> prova) =>
        Bancada.Rodar(app =>
        {
            app.MapGet("/ofertas/{loja}", IResult (string loja) => loja switch
            {
                "Norte" => Results.Ok(new Oferta(loja, 3400, 900)),
                "Sul" => Results.Ok(new Oferta(loja, 3800, 200)),
                "Leste" => Results.Ok(new Oferta(loja, 4100, 0)),
                _ => Results.NotFound()
            });
        }, prova);

    public static Task<int> Provar(bool exceder) => ComLojas(async origem =>
    {
        var dentro = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var abrir = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task Pausa(CancellationToken ct) =>
            dentro.TrySetResult() ? abrir.Task.WaitAsync(ct) : Task.CompletedTask;

        using var painel = new Painel(origem, exceder ? 2 : 1, Pausa);
        return await Bancada.Rodar(app =>
        {
            app.MapGet("/painel", (CancellationToken ct) => painel.Atender(ct));
        }, async cliente =>
        {
            var primeiro = Boletim.Pedir(cliente, "/painel");
            int segundo;
            try
            {
                await dentro.Task.WaitAsync(TimeSpan.FromSeconds(5));
                segundo = await Boletim.Pedir(cliente, "/painel");
            }
            finally { abrir.TrySetResult(); }
            int inicial = await primeiro;
            int depois = await Boletim.Pedir(cliente, "/painel");
            Console.WriteLine($"primeiro={inicial} segundo={segundo} depois={depois}");
            if (!painel.Conferir() || inicial != 200 || depois != 200) return 33;
            return segundo switch { 503 => 0, 200 => 32, _ => 33 };
        });
    });
}

record Boletim(int Entregue, Resumo Lote)
{
    public static async Task<int> Pedir(HttpClient cliente, string rota)
    {
        using var resposta = await cliente.GetAsync(rota);
        if (resposta.IsSuccessStatusCode)
        {
            var lido = await resposta.Content.ReadFromJsonAsync<Boletim>();
            if (lido != new Boletim(4000, new Resumo(8, 7, 37800)))
                throw new InvalidDataException("Boletim incorreto");
        }
        return (int)resposta.StatusCode;
    }
}
