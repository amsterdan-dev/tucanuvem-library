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

        var inicial = await Ver("mare");
        var pausa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var liberar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var volta = Restaurar("ipe", copia, () =>
        {
            pausa.SetResult();
            return liberar.Task.WaitAsync(TimeSpan.FromSeconds(20));
        });
        await pausa.Task.WaitAsync(TimeSpan.FromSeconds(10));
        bool durante;
        try
        {
            var leituras = await Task.WhenAll(Ver("ipe"), Ver("mare"));
            using var sem = await Chamar(http, "x", "ipe", "ipe");
            using var indevida = await Chamar(http, "lia", "mare", "mare", HttpMethod.Put);
            using var autorizada = await Chamar(http, "rui", "mare", "mare", HttpMethod.Put);
            string entregue = await Ver("mare");
            durante = leituras.SequenceEqual(["Engano", "Revisão"]) && (int)sem.StatusCode == 401
                && (int)indevida.StatusCode == 403 && (int)autorizada.StatusCode == 204
                && entregue == "Entregue";
            Console.WriteLine($"antes={inicial} intervalo={string.Join("/", leituras)} envio={entregue}");
        }
        finally { liberar.TrySetResult(); }
        await volta;
        string a = await Ver("ipe"), b = await Ver("mare");
        var final = Iniciais[1] with { Servico = "Entregue" };
        Console.WriteLine($"Ipê={a} Maré={b}");
        Exigir(inicial == "Revisão" && durante && a == "Pintura" && b == "Entregue"
               && (await Consultar("ipe"))!.Recibo.SequenceEqual(Recibo(Iniciais[0]))
               && (await Consultar("mare"))!.Recibo.SequenceEqual(Recibo(final)),
               "plantão inconsistente");
    }
}
