using System.Globalization;
using System.Net.ServerSentEvents;

static partial class Central
{
    static IResult Enviar(IEnumerable<Mensagem> mensagens)
    {
        var eventos = mensagens.Select(m => new SseItem<string>(m.Texto)
        {
            EventId = m.Posicao.ToString(CultureInfo.InvariantCulture)
        });
        return TypedResults.ServerSentEvents<string>(eventos.ToAsyncEnumerable());
    }

    public static async Task Aula04(bool erro, string[] args)
    {
        await using var app = Servidor();
        app.MapGet("/retomar", IResult (HttpRequest req) =>
        {
            string inicio = req.Headers["Last-Event-ID"].ToString();
            if (inicio == "") inicio = "0";
            if (!long.TryParse(inicio, NumberStyles.None, CultureInfo.InvariantCulture, out var p) || p > 3)
                return Results.BadRequest();
            return Enviar(Historico.Where(m => m.Sala == "azul" && (erro ? m.Posicao >= p : m.Posicao > p)));
        });
        var nota = new Mensagem("azul", 4, "Anote\n\nid: 99\ndata: balcão");
        app.MapGet("/nota", () => Enviar([nota]));
        using var http = await Cliente(app);
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(8));

        async Task<List<(string Id, string Texto)>> LerEventos(string caminho, string? ultimo = null)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, caminho);
            if (ultimo is not null) req.Headers.Add("Last-Event-ID", ultimo);
            using var r = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, prazo.Token);
            r.EnsureSuccessStatusCode();
            Exigir(r.Content.Headers.ContentType?.MediaType == "text/event-stream", "tipo de resposta");
            using var corpo = await r.Content.ReadAsStreamAsync(prazo.Token);
            var lidos = new List<(string, string)>();
            await foreach (var item in SseParser.Create(corpo).EnumerateAsync(prazo.Token))
                lidos.Add((item.EventId ?? "", item.Data));
            return lidos;
        }

        var notaLida = await LerEventos("/nota");
        Exigir(notaLida.SequenceEqual([("4", nota.Texto)]), "nota dividida");
        using var manual = new MemoryStream(Encoding.UTF8.GetBytes(Evento(nota)));
        var partes = await SseParser.Create(manual).EnumerateAsync(prazo.Token).ToListAsync(prazo.Token);
        Exigir(partes.Count == 2 && partes[1].EventId == "99", "controle manual");
        Console.WriteLine($"eventos na nota={notaLida.Count} no controle manual={partes.Count}");

        var todas = await LerEventos("/retomar");
        var noFim = await LerEventos("/retomar", "3");
        var faltantes = await LerEventos("/retomar", "1");
        foreach (var item in faltantes) Console.WriteLine($"{item.Id} {item.Texto}");
        foreach (var valor in new[] { "-1", "4", "x" })
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "/retomar");
            req.Headers.Add("Last-Event-ID", valor);
            using var invalido = await http.SendAsync(req, prazo.Token);
            Exigir((int)invalido.StatusCode == 400, "posição inválida");
        }
        Exigir(todas.SequenceEqual([("1", "Onde ficou a caixa?"), ("2", "Na portaria."),
                                    ("3", "Peça a ficha 27.")]) && noFim.Count == 0 &&
               faltantes.SequenceEqual([("2", "Na portaria."), ("3", "Peça a ficha 27.")]),
               "retomada duplicada");
    }
}
