using System.Net.Http.Json;
using System.Text.Json.Serialization;

record Oferta(string Loja, [property: JsonRequired] int Livro,
    [property: JsonRequired] int Frete)
{
    public int Total => checked(Livro + Frete);
}

static class Cotacao
{
    public static readonly string[] Lojas = ["Norte", "Sul", "Leste"];

    public static async Task<Oferta> Ler(HttpClient cliente, string loja, CancellationToken ct = default)
    {
        Console.WriteLine($"pedi {loja}");
        var oferta = await cliente.GetFromJsonAsync<Oferta>("/ofertas/" + loja, ct);
        if (oferta == null || oferta.Loja != loja || oferta.Livro < 0 || oferta.Frete < 0)
            throw new InvalidDataException(loja);
        Console.WriteLine($"recebi {loja} total={oferta.Total}");
        return oferta;
    }

    public static async Task<Oferta[]> EmFila(HttpClient cliente)
    {
        var lista = new List<Oferta>();
        foreach (string loja in Lojas)
            lista.Add(await Ler(cliente, loja));
        return lista.ToArray();
    }

    public static int Escolher(Oferta[] ofertas)
    {
        if (!ofertas.Select(o => o.Loja).SequenceEqual(Lojas)) return 13;
        var melhor = ofertas.OrderBy(o => o.Total)
            .ThenBy(o => o.Loja, StringComparer.Ordinal).First();
        Console.WriteLine($"escolha={melhor.Loja} entregue={melhor.Total}");
        return melhor == new Oferta("Sul", 3800, 200) ? 0 : 14;
    }
}
