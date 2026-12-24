static partial class Viagem
{
    public static async Task Aula06(bool erro, string[] args)
    {
        await Preparar();
        await using var hotel = Hotel();
        using var fornecedor = await Cliente(hotel);
        using var reserva = await fornecedor.PutAsync("/quartos/V7", null);
        var destinos = new Dictionary<string, Uri> { ["hospedagem"] = fornecedor.BaseAddress! };
        await using var entrada = Servidor();
        entrada.MapGet("/viagens/{id}", async (string id) =>
        {
            if (!destinos.TryGetValue("hospedagem", out var uri))
                return erro ? Results.Text("reservado") : Results.StatusCode(503);
            string estado = await fornecedor.GetStringAsync(new Uri(uri, "/quartos/" + Uri.EscapeDataString(id)));
            return Results.Text("quarto=" + estado);
        });
        using var agencia = await Cliente(entrada);
        string antes = await agencia.GetStringAsync("/viagens/V7");
        destinos.Remove("hospedagem");
        using var depois = await agencia.GetAsync("/viagens/V7");
        bool nome = (await Dns.GetHostAddressesAsync("db")).Length > 0;
        Console.WriteLine($"{antes} sem destino={(int)depois.StatusCode} DNS={nome}");
        if (erro && (antes != "quarto=reservado" || !nome || (int)depois.StatusCode != 200 ||
                     await depois.Content.ReadAsStringAsync() != "reservado"))
            throw new Exception("controle do destino");
        Exigir(antes == "quarto=reservado" && (int)depois.StatusCode == 503 && nome,
               "destino adivinhado");
    }
}
