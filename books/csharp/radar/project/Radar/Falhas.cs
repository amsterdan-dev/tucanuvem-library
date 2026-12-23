static class Falhas
{
    public static Task<int> Executar(bool primeira) =>
        Bancada.Rodar(app =>
        {
            app.MapGet("/ofertas/{loja}", IResult (string loja) => loja switch
            {
                "Norte" => Results.StatusCode(502),
                "Sul" => Results.Ok(new Oferta("Sul", 3800, 200)),
                "Leste" => Results.StatusCode(503),
                _ => Results.NotFound()
            });
        }, async cliente =>
        {
            var pedidos = Cotacao.Lojas.Select(loja => Cotacao.Ler(cliente, loja)).ToArray();
            var conjunto = Task.WhenAll(pedidos);
            try { await conjunto; }
            catch (HttpRequestException erro) when (conjunto.IsFaulted)
            {
                Console.WriteLine($"await observou {(int?)erro.StatusCode}");
            }

            var falhas = new List<string>();
            int aceitas = 0;
            for (int i = 0; i < pedidos.Length; i++)
            {
                var tarefa = pedidos[i];
                if (tarefa.IsCompletedSuccessfully)
                {
                    var oferta = await tarefa;
                    Console.WriteLine($"parcial {oferta.Loja}={oferta.Total}");
                    if (oferta is { Loja: "Sul", Total: 4000 }) aceitas++;
                }
                else if (tarefa.IsFaulted &&
                    tarefa.Exception!.InnerException is HttpRequestException erro)
                {
                    if (!primeira || falhas.Count == 0)
                        falhas.Add($"{Cotacao.Lojas[i]}={(int?)erro.StatusCode}");
                }
            }
            int total = conjunto.Exception?.Flatten().InnerExceptions.Count ?? 0;
            Console.WriteLine($"agregadas={total} registradas={falhas.Count} {string.Join(" ", falhas)}");
            Console.WriteLine("Comparação incompleta. Compra suspensa.");
            return aceitas == 1 && total == 2 && falhas.SequenceEqual(["Norte=502", "Leste=503"])
                ? 0 : 20;
        });
}
