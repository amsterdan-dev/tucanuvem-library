using System.Net;
using System.Text.Json;
using System.Security.Authentication;

static class Relatorio
{
    private record Ficha(int Id, string Titulo);

    private static bool FichaValida(byte[] corpo)
    {
        try
        {
            return JsonSerializer.Deserialize<Ficha>(corpo, JsonSerializerOptions.Web)
                is { Id: 42, Titulo: "A terceira margem" };
        }
        catch (JsonException) { return false; }
    }

    public static async Task<int> Medir(string alvo)
    {
        if (alvo is not ("https://feira:8443/api/livros/42" or "https://feira:8443/api/livros/43"))
            return 2;
        using var rede = new Rede();
        using var http = Versoes.Cliente(HttpVersion.Version20);
        string? anterior = null;
        string? ipAnterior = null;
        for (int visita = 1; visita <= 2; visita++)
        {
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            var ct = limite.Token;
            rede.Iniciar();
            using var r = await http.GetAsync(alvo, HttpCompletionOption.ResponseHeadersRead, ct);
            double cabecalhos = rede.Agora;
            var corpo = await r.Content.ReadAsByteArrayAsync(ct);
            double fim = rede.Agora;
            var marcos = rede.Ler();
            var envio = marcos.LastOrDefault(m => m.Nome == "RequestHeadersStart");
            var abertura = marcos.LastOrDefault(m => m.Nome == "ConnectionEstablished"
                && envio?.Id != null && m.Id == envio.Id);
            bool reaproveitou = envio?.Id != null && envio.Id == anterior;
            string? ip = reaproveitou ? ipAnterior : abertura?.Ip;
            Console.WriteLine($"Visita {visita} {alvo} IP={ip ?? "indisponível"}");
            Console.WriteLine($"Conexão {envio?.Id ?? "?"} " +
                (reaproveitou ? "reutilizada" : abertura != null ? "nova" : "indisponível"));

            foreach (var (nome, evento) in new[] {
                ("DNS", "Resolution"), ("TCP", "Connect"), ("TLS", "Handshake") })
            {
                var inicio = marcos.FirstOrDefault(m => m.Nome == evento + "Start");
                var final = marcos.LastOrDefault(m => m.Nome == evento + "Stop");
                if (inicio != null && final != null && final.Ms >= inicio.Ms)
                    Console.WriteLine($"{nome} [{inicio.Ms:F2}, {final.Ms:F2}] ms");
                else Console.WriteLine(nome + (reaproveitou ? " dispensado pelo pool" : " indisponível"));
            }
            var tls = marcos.LastOrDefault(m => m.Nome == "HandshakeStop");
            if (int.TryParse(tls?.Tls, out int versao))
                Console.WriteLine($"TLS negociado {(SslProtocols)versao}");
            Console.WriteLine($"HTTP/{r.Version} {(int)r.StatusCode} {r.Content.Headers.ContentType}");
            Console.WriteLine($"Até cabeçalhos {cabecalhos:F2} ms, leitura {fim - cabecalhos:F2} ms");
            Console.WriteLine($"Total {fim:F2} ms, {corpo.Length} bytes");
            if (!r.IsSuccessStatusCode) return 24;
            if (r.StatusCode != HttpStatusCode.OK ||
                !string.Equals(r.Content.Headers.ContentType?.MediaType,
                    "application/json", StringComparison.OrdinalIgnoreCase) ||
                !FichaValida(corpo))
            {
                Console.Error.WriteLine("Esperava 200 com a ficha 42 em JSON.");
                return 1;
            }
            anterior = envio?.Id;
            ipAnterior = ip;
        }
        return 0;
    }
}
