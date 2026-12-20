static class Ensaio
{
    public static async Task<int> Pronta(string origem)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
        try
        {
            using var resposta = await http.GetAsync($"{origem}/pronta");
            Console.WriteLine($"pronta={(int)resposta.StatusCode}");
            return resposta.StatusCode == System.Net.HttpStatusCode.OK ? 0 : 14;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Console.Error.WriteLine("Prontidão sem resposta");
            return 14;
        }
    }

    public static async Task<int> Provar(string origem)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        var turno = new DateTimeOffset(2030, 1, 5, 12, 0, 0, TimeSpan.Zero);
        var a = new Pedido(Guid.NewGuid(), Guid.NewGuid(), "Bia", turno);
        var b = a with { Id = Guid.NewGuid(), Cliente = "Caio" };
        Console.WriteLine($"oficina={a.Oficina}");

        async Task<int> Enviar(Pedido pedido)
        {
            using var r = await http.PostAsJsonAsync($"{origem}/agendamentos", pedido);
            if (r.IsSuccessStatusCode && await r.Content.ReadFromJsonAsync<Pedido>() != pedido)
                throw new InvalidOperationException("Recibo divergente");
            return (int)r.StatusCode;
        }

        var dupla = await Task.WhenAll(Enviar(a), Enviar(b));
        Console.WriteLine($"Bia={dupla[0]} Caio={dupla[1]}");
        if (!dupla.Order().SequenceEqual([201, 409])) return 15;
        var aceito = dupla[0] == 201 ? a : b;
        var repetir = await Enviar(aceito);
        var alterar = await Enviar(aceito with { Horario = turno.AddHours(1) });
        var invalido = await Enviar(aceito with { Cliente = "" });
        Console.WriteLine($"repetir={repetir} alterar={alterar} inválido={invalido}");
        if ((repetir, alterar, invalido) != (200, 409, 400)) return 15;
        var nome = await Enviar(aceito with { Cliente = "Dora" });
        var local = aceito with { Horario = turno.ToOffset(TimeSpan.FromHours(-3)) };
        int mesmo = await Enviar(local);
        int outro = await Enviar(local with { Id = Guid.NewGuid() });
        int segundo = await Enviar(aceito with { Id = Guid.NewGuid(), Horario = turno.AddSeconds(1) });
        Console.WriteLine($"nome={nome} instante={mesmo} outro={outro} segundo={segundo}");
        return (nome, mesmo, outro, segundo) == (409, 200, 409, 400) ? 0 : 15;
    }
}
