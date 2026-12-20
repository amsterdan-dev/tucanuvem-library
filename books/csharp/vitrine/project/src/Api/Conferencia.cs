using System.Net.Http.Json;

public static class Conferencia
{
    public static bool Confere(int loja, Item[]? itens) =>
        itens is { Length: 5 } &&
        itens.SequenceEqual(Enumerable.Range(1, 5)
            .Select(i => new Item(i, loja * 1000 + i)
            {
                Revisao = (loja, i) switch { (1, 2) => 4, (1, 4) => 7, _ => 1 }
            }));

    public static async Task<int> Executar()
    {
        using var http = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:8080/"), Timeout = TimeSpan.FromSeconds(5)
        };
        foreach (int loja in new[] { 1, 2 })
        {
            var itens = await http.GetFromJsonAsync<Item[]>($"busca/{loja}");
            if (!Confere(loja, itens)) return 3;
        }
        return 0;
    }
}
