static class Plantao
{
    static TaskCompletionSource Sinal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static async Task<int> Comparar(bool justo)
    {
        int a = await Rodada(justo, "A", "B");
        int b = await Rodada(justo, "B", "A");
        return a == b ? a : 35;
    }

    static Task<int> Rodada(bool justo, string primeira, string outra) =>
        Painel.ComLojas(async origem =>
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
                    if (escola == primeira && ordem <= 2)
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
            var inicial = Pedir(primeira + "/1");
            Task<int>? repetida = null;
            int vizinha;
            try
            {
                await entrou[0].Task.WaitAsync(prazo);
                repetida = Pedir(primeira + "/2");
                await Task.WhenAny(entrou[1].Task, repetida).WaitAsync(prazo);
                vizinha = await Pedir(outra + "/1");
                Console.WriteLine($"{outra}1={vizinha} vagas durante a pausa={total.CurrentCount}");
                abrir[1].TrySetResult();
                await repetida;
            }
            catch
            {
                foreach (var porta in abrir) porta.TrySetResult();
                await Boletim.Drenar(inicial, repetida);
                throw;
            }
            abrir[0].TrySetResult();

            int um = await inicial, dois = await repetida;
            int volta = await Pedir(primeira + "/3");
            int aceitos = new[] { um, dois, vizinha }.Count(x => x == 200);
            Console.WriteLine($"{primeira}1={um} {primeira}2={dois} aceitos={aceitos} volta={volta} livres={total.CurrentCount}");
            if (!painel.Conferir() || total.CurrentCount != 2 || escolaA.CurrentCount != teto ||
                escolaB.CurrentCount != teto || um != 200 || volta != 200 || aceitos != 2)
                return 35;
            return (dois, vizinha) switch { (200, 503) => 34, (429, 200) => 0, _ => 35 };
        });
    });
}
