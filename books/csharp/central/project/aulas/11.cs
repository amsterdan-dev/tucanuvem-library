static partial class Central
{
    public static async Task Aula11(bool erro, string[] args)
    {
        await Preparar();
        await Registrar("azul", "a", "Antes");
        await using var b = await Abrir();
        var sinais = new List<string>();
        b.Notification += (_, n) => sinais.Add(n.Payload);
        await Alterar(b, "LISTEN central");
        await Registrar("azul", "b", "Depois");
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(6));
        while (sinais.Count == 0) await b.WaitAsync(prazo.Token);
        await Alterar(b, "UNLISTEN central");
        var itens = await Ler("azul", erro ? 1 : 0);
        Console.WriteLine($"sinais={sinais.Count} fatos={itens.Length}");
        Exigir(sinais.SequenceEqual(["azul"]) &&
            itens.Select(m => m.Texto).SequenceEqual(["Antes","Depois"]), "cursor adiantado na réplica");
    }
}
