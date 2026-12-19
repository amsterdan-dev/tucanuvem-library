static partial class Central
{
    public static async Task Aula02(bool erro, string[] args)
    {
        await using var app = Servidor();
        long publicada = 0;
        app.MapGet("/avisos", (long apos) =>
            Historico.Where(m => m.Sala == "azul" && m.Posicao > apos && m.Posicao <= publicada).ToArray());
        using var http = await Cliente(app);
        int vazias = 0;
        var lidas = new List<long>();
        for (int rodada = 1; rodada <= 6; rodada++)
        {
            if (rodada == 2 || rodada == 5) Interlocked.Increment(ref publicada);
            long apos = erro ? 0 : lidas.LastOrDefault();
            var respostas = await http.GetFromJsonAsync<Mensagem[]>($"/avisos?apos={apos}");
            if (respostas!.Length == 0) vazias++;
            foreach (var m in respostas) lidas.Add(m.Posicao);
        }
        Console.WriteLine($"pedidos=6 vazios={vazias} itens={lidas.Count}");
        Exigir(vazias == 4 && lidas.SequenceEqual([1L, 2L]), "consulta repetitiva");
    }
}
