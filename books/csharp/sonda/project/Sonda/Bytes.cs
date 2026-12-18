using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;

static class Bytes
{
    public static async Task<int> Medir(bool truncar)
    {
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var ct = prazo.Token;
        if (truncar) return await Interromper(ct);

        using var tcp = new TcpClient();
        await tcp.ConnectAsync("feira", 8443, ct);
        using var tls = new SslStream(tcp.GetStream());
        var opcoes = Canal.Opcoes("feira");
        opcoes.ApplicationProtocols = [SslApplicationProtocol.Http11];
        await tls.AuthenticateAsClientAsync(opcoes, ct);
        var pedido = "GET /etiqueta HTTP/1.1\r\nHost: feira:8443\r\nConnection: close\r\n\r\n";
        await tls.WriteAsync(Encoding.ASCII.GetBytes(pedido), ct);
        using var dados = new MemoryStream();
        var buffer = new byte[256];
        int n;
        while ((n = await tls.ReadAsync(buffer, ct)) > 0)
        {
            if (dados.Length + n > 4096) throw new InvalidDataException("Resposta grande");
            dados.Write(buffer, 0, n);
        }
        var resposta = Encoding.UTF8.GetString(dados.ToArray());
        Console.WriteLine(pedido + resposta);
        using var http = new HttpClient(new SocketsHttpHandler
        {
            UseProxy = false, SslOptions = Canal.Opcoes("feira")
        });
        var corpo = await http.GetStringAsync("https://feira:8443/etiqueta", ct);
        int tamanho = Encoding.UTF8.GetByteCount(corpo);
        Console.WriteLine($"{corpo.Length} unidades UTF-16, {tamanho} bytes");
        return corpo == "Ação" && resposta.StartsWith("HTTP/1.1 200 ") &&
            resposta.Contains($"\r\nContent-Length: {tamanho}\r\n") &&
            resposta.EndsWith("\r\n\r\n" + corpo, StringComparison.Ordinal) ? 0 : 1;
    }

    static async Task<int> Interromper(CancellationToken ct)
    {
        using var origem = new TcpListener(IPAddress.Loopback, 0);
        origem.Start();
        using var http = new HttpClient(new HttpClientHandler { UseProxy = false });
        var chamada = http.GetAsync($"http://{origem.LocalEndpoint}/",
            HttpCompletionOption.ResponseHeadersRead, ct);
        using var par = await origem.AcceptTcpClientAsync(ct);
        var canal = par.GetStream();
        using var leitor = new StreamReader(canal);
        while (await leitor.ReadLineAsync(ct) is { Length: > 0 }) { }
        await canal.WriteAsync("HTTP/1.1 200 OK\r\nContent-Length: 6\r\n\r\nA"u8.ToArray(), ct);
        par.Client.Shutdown(SocketShutdown.Send);
        using var resposta = await chamada;
        resposta.EnsureSuccessStatusCode();
        Console.WriteLine("Cabeçalhos 200 recebidos");
        try
        {
            await resposta.Content.ReadAsByteArrayAsync(ct);
            return 1;
        }
        catch (HttpRequestException e) when
            (e.InnerException is HttpIOException { HttpRequestError: HttpRequestError.ResponseEnded })
        {
            Console.Error.WriteLine("Corpo interrompido após 200");
            return 23;
        }
    }
}
