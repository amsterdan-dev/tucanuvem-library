sealed class Painel(HttpClient origem, int calculos, Func<CancellationToken, Task> aposAdmissao)
    : IDisposable
{
    readonly Portaria rede = new(2);
    int consultas, execucoes;
    readonly SemaphoreSlim cpu = new(calculos, calculos);

    async Task<Oferta> Consultar(string loja, CancellationToken ct)
    {
        Oferta? oferta = null;
        await rede.Usar(async () => oferta = await Cotacao.Ler(origem, loja, ct), ct);
        Interlocked.Increment(ref consultas);
        return oferta!;
    }

    Resumo Calcular()
    {
        Interlocked.Increment(ref execucoes);
        return Pacotes.Contar(2, 0, 2);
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
            var lote = Calcular();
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
        if (!await VitrinePausada.Medir()) return 33;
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
            catch
            {
                abrir.TrySetResult();
                await Boletim.Drenar(primeiro);
                throw;
            }
            abrir.TrySetResult();
            int inicial = await primeiro;
            int depois = await Boletim.Pedir(cliente, "/painel");
            Console.WriteLine($"primeiro={inicial} segundo={segundo} depois={depois}");
            Console.WriteLine($"consultas concluídas={painel.consultas}");
            Console.WriteLine($"cálculos executados={painel.execucoes}");
            if (!painel.Conferir() || inicial != 200 || depois != 200 || painel.consultas != 9 ||
                painel.execucoes != (exceder ? 3 : 2))
                return 33;
            return segundo switch { 503 => 0, 200 => 32, _ => 33 };
        });
    });
}

record Boletim(int Entregue, Resumo Lote)
{
    public static async Task Drenar(params Task?[] pedidos)
    {
        foreach (var pedido in pedidos)
        {
            if (pedido is null) continue;
            try { await pedido; }
            catch (Exception erro)
            {
                Console.Error.WriteLine($"Pedido aguardado na limpeza: {erro.Message}");
            }
        }
    }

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

sealed class VitrinePausada : HttpMessageHandler
{
    public readonly TaskCompletionSource Abrir =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Entraram;
    public int Canceladas;
    public string? Amostra;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage pedido, CancellationToken ct)
    {
        Interlocked.Increment(ref Entraram);
        using var aviso = ct.Register(() => Interlocked.Increment(ref Canceladas));
        // Só a bancada abre o portão. A contagem vem antes de devolver as vagas.
        await Abrir.Task;
        ct.ThrowIfCancellationRequested();
        var nome = pedido.RequestUri!.Segments[^1];
        string json = Amostra ?? System.Text.Json.JsonSerializer.Serialize(
            new { loja = nome, livro = 4100, frete = 0 });
        return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
    }

    public static async Task<bool> Medir()
    {
        var loja = new VitrinePausada();
        using var cliente = new HttpClient(loja) { BaseAddress = new Uri("http://bancada/") };
        using var painel = new Painel(cliente, 1, _ => Task.CompletedTask);
        using var saida = new CancellationTokenSource();
        var a = painel.Atender(saida.Token);
        var b = painel.Atender(saida.Token);
        int durante = loja.Entraram;
        saida.Cancel();
        int avisos = loja.Canceladas;
        loja.Abrir.TrySetResult();
        var dupla = Task.WhenAll(a, b);
        try { await dupla; }
        catch (OperationCanceledException) when (dupla.IsCanceled) { }
        Console.WriteLine($"em voo={durante} avisos={avisos} iniciadas={loja.Entraram}");
        if (durante != 2 || avisos != 2 || loja.Entraram != 2 ||
            !a.IsCanceled || !b.IsCanceled || !painel.Conferir()) return false;

        async Task<Oferta> Ler() => await Cotacao.Ler(cliente, "Leste");
        if ((await Ler()).Total != 4100) return false;
        loja.Amostra = """{"loja":"Leste","livro":4100}""";
        try { await Ler(); return false; }
        catch (System.Text.Json.JsonException) { }
        loja.Amostra = """{"loja":"Leste","livro":2147483647,"frete":1}""";
        try { await Ler(); return false; }
        catch (OverflowException) { }
        Console.WriteLine("Frete zero aceito, ausência e estouro recusados");
        return true;
    }
}
