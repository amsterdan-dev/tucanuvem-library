static partial class Central
{
    static string Evento(Mensagem m, bool erro = false) =>
        $"id: {m.Posicao}\ndata: {m.Texto}\n" + (erro ? "" : "\n");

    public static async Task Aula03(bool erro, string[] args)
    {
        await using var app = Servidor();
        var liberar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        app.MapGet("/fluxo", async (HttpContext ctx) =>
        {
            ctx.Response.ContentType = "text/event-stream";
            await ctx.Response.WriteAsync(Evento(Historico[0], erro) + ": pulso\n");
            await ctx.Response.Body.FlushAsync();
            await liberar.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await ctx.Response.WriteAsync(Evento(Historico[1]));
        });
        using var http = await Cliente(app);
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var r = await http.GetAsync("/fluxo", HttpCompletionOption.ResponseHeadersRead, prazo.Token);
        using var leitor = new StreamReader(await r.Content.ReadAsStreamAsync());
        try
        {
            var id = await leitor.ReadLineAsync(prazo.Token);
            var dado = await leitor.ReadLineAsync(prazo.Token);
            var fim = await leitor.ReadLineAsync(prazo.Token);
            Console.WriteLine($"{id} delimitador={fim == ""}");
            Exigir(r.Content.Headers.ContentType?.MediaType == "text/event-stream" &&
                id == "id: 1" && dado == "data: Onde ficou a caixa?" && fim == "", "evento sem limite");
        }
        finally { liberar.TrySetResult(); }
        if (await leitor.ReadLineAsync(prazo.Token) != ": pulso" ||
            await leitor.ReadLineAsync(prazo.Token) != "id: 2" ||
            await leitor.ReadLineAsync(prazo.Token) != "data: Na portaria." ||
            await leitor.ReadLineAsync(prazo.Token) != "")
            throw new Exception("segundo evento incompleto");
        Console.WriteLine("id: 2 delimitador=True");
    }
}
