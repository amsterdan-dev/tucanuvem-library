static class Plantao
{
    static TaskCompletionSource Sinal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static Task<int> Comparar(bool justo) => Painel.ComLojas(async origem =>
    {
        using var painel = new Painel(origem, 1, _ => Task.CompletedTask);
        using var total = new SemaphoreSlim(2, 2);
        int teto = justo ? 1 : 2;
        using var escolaA = new SemaphoreSlim(teto, teto);
        using var escolaB = new SemaphoreSlim(teto, teto);
        var entrou = new[] { Sinal(), Sinal() };
        var abrir = new[] { Sinal(), Sinal() };

        async Task<IResult> Atender(string escola, int ordem, CancellationToken ct)
        {
            if (escola is not ("A" or "B") || ordem is < 1 or > 3)
                return Results.BadRequest();
            var local = escola == "A" ? escolaA : escolaB;
            if (!await local.WaitAsync(0, ct)) return Results.StatusCode(429);
            try
            {
                if (!await total.WaitAsync(0, ct)) return Results.StatusCode(503);
                try
                {
                    if (escola == "A" && ordem <= 2)
                    {
                        entrou[ordem - 1].TrySetResult();
                        await abrir[ordem - 1].Task.WaitAsync(ct);
                    }
                    return await painel.Atender(ct);
                }
                finally { total.Release(); }
            }
            finally { local.Release(); }
        }

        return await Bancada.Rodar(app =>
        {
            app.MapGet("/escolas/{escola}/{ordem:int}", Atender);
        }, async cliente =>
        {
            Task<int> Pedir(string pedido) => Boletim.Pedir(cliente, "/escolas/" + pedido);
            var prazo = TimeSpan.FromSeconds(5);
            var a1 = Pedir("A/1");
            Task<int>? a2 = null;
            int b1;
            try
            {
                await entrou[0].Task.WaitAsync(prazo);
                a2 = Pedir("A/2");
                await Task.WhenAny(entrou[1].Task, a2).WaitAsync(prazo);
                b1 = await Pedir("B/1");
                Console.WriteLine($"B1={b1} vagas durante a pausa={total.CurrentCount}");
                abrir[1].TrySetResult();
                await a2;
            }
            finally
            {
                foreach (var porta in abrir) porta.TrySetResult();
            }

            int um = await a1, dois = await a2;
            int volta = await Pedir("A/3");
            int aceitos = new[] { um, dois, b1 }.Count(x => x == 200);
            Console.WriteLine($"A1={um} A2={dois} aceitos={aceitos} volta={volta} livres={total.CurrentCount}");
            if (!painel.Conferir() || total.CurrentCount != 2 || escolaA.CurrentCount != teto ||
                escolaB.CurrentCount != teto || um != 200 || volta != 200 || aceitos != 2)
                return 35;
            return (dois, b1) switch { (200, 503) => 34, (429, 200) => 0, _ => 35 };
        });
    });
}
