using System.Net.WebSockets;

static partial class Central
{
    static async Task<string> LerTexto(WebSocket ws, bool erro, CancellationToken ct)
    {
        byte[] parte = new byte[4];
        using var bytes = new MemoryStream();
        WebSocketReceiveResult r;
        do
        {
            r = await ws.ReceiveAsync(new ArraySegment<byte>(parte), ct);
            if (r.MessageType != WebSocketMessageType.Text || bytes.Length + r.Count > 512)
                throw new InvalidDataException();
            bytes.Write(parte, 0, r.Count);
        } while (!erro && !r.EndOfMessage);
        return new UTF8Encoding(false, true).GetString(bytes.ToArray());
    }

    public static async Task Aula05(bool erro, string[] args)
    {
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var ct = prazo.Token;
        await using var app = Servidor();
        app.UseWebSockets();
        app.MapGet("/conversa", async (HttpContext ctx) =>
        {
            if (!ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 400; return; }
            using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
            string texto = await LerTexto(ws, false, ct);
            await ws.SendAsync(Encoding.UTF8.GetBytes(texto).AsMemory(), WebSocketMessageType.Text, true, ct);
            await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "fim", ct);
        });
        using var http = await Cliente(app);
        using var cliente = new ClientWebSocket();
        var uri = new UriBuilder(http.BaseAddress!) { Scheme = "ws", Path = "/conversa" };
        await cliente.ConnectAsync(uri.Uri, ct);
        byte[] pedido = Encoding.UTF8.GetBytes("Bia: peça a ficha");
        await cliente.SendAsync(pedido.AsMemory(0, 8), WebSocketMessageType.Text, false, ct);
        await cliente.SendAsync(pedido.AsMemory(8), WebSocketMessageType.Text, true, ct);
        var volta = await LerTexto(cliente, erro, ct);
        await cliente.CloseAsync(WebSocketCloseStatus.NormalClosure, "recebi", ct);
        Console.WriteLine($"eco={volta}");
        Exigir(volta == "Bia: peça a ficha", "frase cortada");
    }
}
