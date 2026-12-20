static class Amostra
{
    public const string Entrada = "https://oficina.test:8443";

    public static async Task<(string Cor, int Status)> Enviar(HttpClient http, Pedido p, string grupo)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, Entrada + "/agendamentos")
        {
            Content = JsonContent.Create(p)
        };
        req.Headers.ConnectionClose = true;
        req.Headers.Add("X-Grupo", grupo);
        Console.WriteLine($"TENTATIVA {p.Id} {p.Cliente} {p.Horario:O}");
        using var r = await http.SendAsync(req);
        string cor = r.Headers.GetValues("X-Balcao").Single();
        if (r.IsSuccessStatusCode && await r.Content.ReadFromJsonAsync<Pedido>() != p)
            throw new InvalidOperationException("Recibo divergente");
        Console.WriteLine($"PEDIDO {p.Id} {p.Cliente} {p.Horario:O} {cor} {(int)r.StatusCode}");
        return (cor, (int)r.StatusCode);
    }

    public static async Task<int> Medir(int n, Guid oficina)
    {
        if (n is < 10 or > 100) return 22;
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        int controle = 0, piloto = 0;
        var inicio = new DateTimeOffset(2030, 1, 5, 12, 0, 0, TimeSpan.Zero);
        Console.WriteLine($"oficina={oficina}");
        for (int i = 0; i < n; i++)
        {
            var a = new Pedido(oficina, Guid.NewGuid(), "Bia", inicio.AddMinutes(2 * i));
            var b = new Pedido(oficina, Guid.NewGuid(), "Caio", a.Horario.AddMinutes(1));
            var par = await Task.WhenAll(Enviar(http, a, "controle"), Enviar(http, b, "piloto"));
            if (par[0].Cor != "azul" || par[1].Cor != "verde") return 22;
            if (par[0].Status != 201) controle++;
            if (par[1].Status != 201) piloto++;
        }
        Console.WriteLine($"controle={controle}/{n} piloto={piloto}/{n}");
        return Decidir(n, controle, piloto);
    }

    public static int Decidir(int n, int controle, int piloto)
    {
        if (n is < 10 or > 100 || controle != 0 || piloto < 0 || piloto > n) return 22;
        return piloto > 0 ? 23 : 0;
    }
}
