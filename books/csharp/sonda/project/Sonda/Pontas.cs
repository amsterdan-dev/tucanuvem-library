using System.Net;
using System.Net.Http.Json;

static class Pontas
{
    private record Observacao(string Destino, int Porta, string Origem,
        int Temporaria, string Autoridade);

    public static async Task<int> Medir()
    {
        const string servidor = "feira";
        using var http = new HttpClient(new HttpClientHandler { UseProxy = false });
        http.Timeout = TimeSpan.FromSeconds(5);
        var visto = await http.GetFromJsonAsync<Observacao>(
            $"http://{servidor}:8080/conexao")
            ?? throw new InvalidDataException("Sem observação");

        Console.WriteLine($"{visto.Origem}:{visto.Temporaria} -> {visto.Destino}:{visto.Porta}");
        Console.WriteLine($"HTTP pediu {visto.Autoridade}");
        if (visto.Porta != 8080 || visto.Autoridade != "feira:8080" ||
            visto.Temporaria is <= 0 or > 65535 ||
            !IPAddress.TryParse(visto.Origem, out var origem) ||
            !IPAddress.TryParse(visto.Destino, out var destino) ||
            IPAddress.IsLoopback(origem) || IPAddress.IsLoopback(destino) ||
            origem.Equals(IPAddress.Any) || origem.Equals(IPAddress.IPv6Any) ||
            destino.Equals(IPAddress.Any) || destino.Equals(IPAddress.IPv6Any) ||
            origem.Equals(destino))
        {
            Console.Error.WriteLine("Percurso diferente do esperado");
            return 1;
        }
        return 0;
    }
}
