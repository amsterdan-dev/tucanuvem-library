using System.Net;
using System.Net.Http.Json;

static class Versoes
{
    private record Visita(string Conexao, string Protocolo, string Pedido);

    public static HttpClient Cliente(Version versao, bool renovar = false) =>
        new(new SocketsHttpHandler
        {
            UseProxy = false,
            AllowAutoRedirect = false,
            SslOptions = Canal.Opcoes("feira"),
            PooledConnectionLifetime = renovar ? TimeSpan.Zero : TimeSpan.FromMinutes(2)
        })
        {
            BaseAddress = new Uri("https://feira:8443"),
            DefaultRequestVersion = versao,
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Timeout = TimeSpan.FromSeconds(10)
        };

    private static async Task<Visita> Ver(HttpClient cliente, string rota = "/transporte")
    {
        using var r = await cliente.GetAsync(rota);
        r.EnsureSuccessStatusCode();
        var v = await r.Content.ReadFromJsonAsync<Visita>() ?? throw new InvalidDataException();
        string protocolo = r.Version == HttpVersion.Version20 ? "HTTP/2" : $"HTTP/{r.Version}";
        if (v.Protocolo != protocolo || string.IsNullOrWhiteSpace(v.Conexao) ||
            string.IsNullOrWhiteSpace(v.Pedido))
            throw new InvalidDataException("Confira o protocolo e os identificadores da visita.");
        Console.WriteLine($"{v.Protocolo} conexão={v.Conexao} pedido={v.Pedido}");
        return v;
    }

    public static async Task<int> Comparar()
    {
        using var um = Cliente(HttpVersion.Version11);
        var a = await Ver(um);
        var b = await Ver(um);
        if (a.Protocolo != "HTTP/1.1" || a.Conexao != b.Conexao || a.Pedido == b.Pedido)
            return 1;

        using var novo = Cliente(HttpVersion.Version11, true);
        var c = await Ver(novo);
        var d = await Ver(novo);
        if (c.Protocolo != "HTTP/1.1" || d.Protocolo != "HTTP/1.1" || c.Conexao == d.Conexao)
        {
            Console.Error.WriteLine("Esperava duas conexões distintas em HTTP/1.1");
            return 1;
        }

        using var dois = Cliente(HttpVersion.Version20);
        var anterior = await Ver(dois);
        using var isolada = await dois.GetAsync("/transporte?grupo=" + Guid.NewGuid());
        if (isolada.StatusCode != HttpStatusCode.Conflict)
        {
            Console.Error.WriteLine("O grupo com um único pedido deveria terminar em 409");
            return 1;
        }
        Console.WriteLine("Pedido isolado recebeu 409");
        string rota = "/transporte?grupo=" + Guid.NewGuid();
        var par = await Task.WhenAll(Ver(dois, rota), Ver(dois, rota));
        if (par.Any(v => v.Protocolo != "HTTP/2" || v.Conexao != anterior.Conexao)
            || par[0].Pedido == par[1].Pedido) return 1;
        Console.WriteLine("HTTP/1.1 reutilizado e renovado, HTTP/2 com dois pedidos em voo");
        return 0;
    }
}
