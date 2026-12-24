using System.Net.WebSockets;

static partial class Central
{
    sealed class MensagemGrande : Exception { }

    static async Task<string> LerTexto(WebSocket ws, bool erro, CancellationToken ct)
    {
        byte[] parte = new byte[4];
        using var bytes = new MemoryStream();
        WebSocketReceiveResult r;
        do
        {
            r = await ws.ReceiveAsync(new ArraySegment<byte>(parte), ct);
            if (r.MessageType != WebSocketMessageType.Text) throw new InvalidDataException();
            if (bytes.Length + r.Count > 512) throw new MensagemGrande();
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
            string texto;
            try { texto = await LerTexto(ws, false, ct); }
            catch (MensagemGrande)
            {
                await ws.CloseAsync(WebSocketCloseStatus.MessageTooBig, "limite de 512 bytes", ct);
                return;
            }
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

        string limite = new string('ç', 256);
        using var exata = new ClientWebSocket();
        await exata.ConnectAsync(uri.Uri, ct);
        await exata.SendAsync(Encoding.UTF8.GetBytes(limite).AsMemory(), WebSocketMessageType.Text, true, ct);
        if (await LerTexto(exata, false, ct) != limite) throw new Exception("recusou 512 bytes");
        await exata.CloseAsync(WebSocketCloseStatus.NormalClosure, "recebi", ct);

        using var maior = new ClientWebSocket();
        await maior.ConnectAsync(uri.Uri, ct);
        byte[] extra = Encoding.UTF8.GetBytes(limite + "!");
        await maior.SendAsync(extra.AsMemory(0, 256), WebSocketMessageType.Text, false, ct);
        await maior.SendAsync(extra.AsMemory(256), WebSocketMessageType.Text, true, ct);
        var fim = await maior.ReceiveAsync(new ArraySegment<byte>(new byte[4]), ct);
        if (fim.MessageType != WebSocketMessageType.Close || fim.CloseStatus != WebSocketCloseStatus.MessageTooBig)
            throw new Exception("não recusou 513 bytes");
        await maior.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "recebi", ct);
        Console.WriteLine($"eco de 512 bytes, 513 encerrou com {(int)fim.CloseStatus.Value}");
    }
}
