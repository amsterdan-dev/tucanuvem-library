static partial class Condominio
{
    public static async Task Aula16(bool erro, string[] args)
    {
        await Bancada();
        var copia = await Exportar("ipe");
        await Gravar("ipe", "Engano");
        await using var app = Servidor();
        Identificar(app);
        const string rota = "/lojas/{loja}/fichas/7";
        app.MapGet(rota, async (HttpContext ctx, string loja) =>
        {
            var v = Resolver(ctx, loja);
            if (v is null) return Results.StatusCode(403);
            var item = await Consultar(erro ? "ipe" : v.Empresa);
            return item is null ? Results.NotFound() : Results.Text(item.Ficha.Servico);
        });
        app.MapPut(rota, async (HttpContext ctx, string loja) =>
        {
            var v = Resolver(ctx, loja);
            if (v is null || !PodeEditar(v)) return Results.StatusCode(403);
            await Gravar(v.Empresa, "Entregue");
            return Results.NoContent();
        });
        using var http = await Cliente(app);
        async Task<string> Ver(string loja)
        {
            using var r = await Chamar(http, "lia", loja, loja);
            return await r.EnsureSuccessStatusCode().Content.ReadAsStringAsync();
        }

        static async Task EsperarPausa(Task pausa, Task volta)
        {
            var primeira = await Task.WhenAny(pausa, volta).WaitAsync(TimeSpan.FromSeconds(10));
            if (primeira == volta)
            {
                await volta;
                throw new Exception("terminou sem avisar a pausa");
            }
            await pausa;
        }

        var semPausa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var rejeitada = Restaurar("ipe", copia with { Modelo = 1 }, () =>
        {
            semPausa.SetResult();
            return Task.CompletedTask;
        });
        try
        {
            await EsperarPausa(semPausa.Task, rejeitada);
            throw new Exception("modelo antigo alcançou a pausa");
        }
        catch (ArgumentException e) when (e.Message == "cópia inválida")
        {
            Console.WriteLine("cópia inválida antes da pausa");
        }

        var inicial = await Ver("mare");
        var pausa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var liberar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var volta = Restaurar("ipe", copia, () =>
        {
            pausa.SetResult();
            return liberar.Task.WaitAsync(TimeSpan.FromSeconds(20));
        });
        await EsperarPausa(pausa.Task, volta);
        await using var local = await Abrir();
        await using var tx = await local.BeginTransactionAsync();
        await using var observador = await Abrir();
        var escrita = Escrever(local, "ipe", "Ensaio");
        bool durante;
        try
        {
            var tempo = Stopwatch.StartNew();
            while (await Valor(observador, """
                SELECT EXISTS (
                    SELECT 1 FROM pg_locks
                    WHERE pid=$1 AND locktype='advisory' AND NOT granted
                      AND cardinality(pg_blocking_pids(pid)) > 0)
                """, local.ProcessID) is not true)
            {
                if (escrita.IsCompleted || tempo.Elapsed > TimeSpan.FromSeconds(5))
                    throw new Exception("não observou espera pela empresa");
                await Task.Delay(25);
            }
            Console.WriteLine("escrita da Ipê espera pela trava");
            var leituras = await Task.WhenAll(Ver("ipe"), Ver("mare"));
            using var sem = await Chamar(http, "x", "ipe", "ipe");
            using var leituraRui = await Chamar(http, "rui", "mare", "mare");
            using var semVinculo = await Chamar(http, "rui", "ipe", "ipe");
            using var divergente = await Chamar(http, "lia", "ipe", "mare");
            Console.WriteLine($"leitura de Rui={(int)leituraRui.StatusCode}/{(int)semVinculo.StatusCode} divergência={(int)divergente.StatusCode}");
            if ((int)leituraRui.StatusCode != 200 ||
                await leituraRui.Content.ReadAsStringAsync() != (erro ? "Engano" : "Revisão") ||
                (int)semVinculo.StatusCode != 403 || (int)divergente.StatusCode != 403)
                throw new Exception("controle de leitura no plantão");
            using var indevida = await Chamar(http, "lia", "mare", "mare", HttpMethod.Put);
            var intermediaria = await Consultar("mare");
            var pelaRota = await Ver("mare");
            bool intacta = pelaRota == (erro ? "Engano" : "Revisão") && intermediaria?.Ficha == Iniciais[1]
                           && intermediaria.Recibo.SequenceEqual(Recibo(Iniciais[1]));
            if ((int)sem.StatusCode != 401 || (int)indevida.StatusCode != 403 || !intacta)
                throw new Exception("controle antes da entrega");
            using var autorizada = await Chamar(http, "rui", "mare", "mare", HttpMethod.Put);
            Console.WriteLine($"sem sessão={(int)sem.StatusCode} Lia={(int)indevida.StatusCode} Rui={(int)autorizada.StatusCode}");
            string entregue = await Ver("mare");
            if (escrita.IsCompleted || (int)autorizada.StatusCode != 204 ||
                (erro && (!leituras.SequenceEqual(["Engano", "Engano"]) || entregue != "Engano")))
                throw new Exception("controle do plantão");
            durante = leituras.SequenceEqual(["Engano", "Revisão"]) && entregue == "Entregue";
            Console.WriteLine($"antes={inicial} intervalo={string.Join("/", leituras)} envio={entregue}");
        }
        finally { liberar.TrySetResult(); }
        await volta;
        await escrita.WaitAsync(TimeSpan.FromSeconds(10));
        await tx.RollbackAsync();
        string a = await Ver("ipe"), b = await Ver("mare");
        var final = Iniciais[1] with { Servico = "Entregue" };
        Console.WriteLine($"Ipê={a} Maré={b}");
        var ipe = await Consultar("ipe");
        var mare = await Consultar("mare");
        if (ipe?.Ficha != Iniciais[0] || !ipe.Recibo.SequenceEqual(Recibo(Iniciais[0])) ||
            mare?.Ficha != final || !mare.Recibo.SequenceEqual(Recibo(final)))
            throw new Exception("dados do plantão");
        if (erro && (inicial != "Engano" || a != "Pintura" || b != a))
            throw new Exception("controle da leitura cruzada");
        Exigir(inicial == "Revisão" && durante && a == "Pintura" && b == "Entregue",
               "plantão inconsistente");
    }
}
