static class Sonda
{
    public static async Task<int> Conferir(string origem, string esperada)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        try
        {
            var versao = await http.GetStringAsync($"{origem}/versao");
            Console.WriteLine($"esperada={esperada} recebida={versao}");
            return versao == esperada ? 0 : 13;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Console.Error.WriteLine($"Falha em /versao: {e.GetType().Name}");
            return 12;
        }
    }
}
