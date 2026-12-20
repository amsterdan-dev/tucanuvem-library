static class Ponte
{
    public static async Task<int> Verificar(string primeira, string segunda)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        var p = new Pedido(Guid.NewGuid(), Guid.NewGuid(), "Bia",
            new DateTimeOffset(2030, 1, 5, 12, 0, 0, TimeSpan.Zero));
        using var criar = await http.PostAsJsonAsync(primeira + "/agendamentos", p);
        var local = p with { Horario = p.Horario.ToOffset(TimeSpan.FromHours(-3)) };
        using var repetir = await http.PostAsJsonAsync(segunda + "/agendamentos", local);
        using var nome = await http.PostAsJsonAsync(segunda + "/agendamentos",
            local with { Cliente = "Dora" });
        Console.WriteLine($"troca de cliente={(int)nome.StatusCode}");
        Console.WriteLine($"{p.Oficina} {primeira}={(int)criar.StatusCode} {segunda}={(int)repetir.StatusCode}");
        return (int)criar.StatusCode == 201 && (int)repetir.StatusCode == 200 &&
            (int)nome.StatusCode == 409 &&
            await criar.Content.ReadFromJsonAsync<Pedido>() == p &&
            await repetir.Content.ReadFromJsonAsync<Pedido>() == p ? 0 : 18;
    }
}
