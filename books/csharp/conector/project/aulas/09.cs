static partial class Conector
{
    record Linha(string Chave, int Caixa);
    record Destino(int Posicao, int Status, int? Operacao);

    static void Lotes(WebApplication app, bool esconder)
    {
        app.MapPost("/lotes", async (Linha[] linhas) =>
        {
            if (linhas.Length is < 1 or > 20) return Results.BadRequest();
            var recibos = new List<Destino>();
            for (int i = 0; i < linhas.Length; i++)
            {
                var l = linhas[i];
                if (l is null || l.Caixa is < 1 or > 99 || string.IsNullOrEmpty(l.Chave)
                    || l.Chave.Length > 80 || l.Chave.Any(c => !char.IsAsciiLetterOrDigit(c)))
                {
                    if (!esconder) recibos.Add(new(i, 422, null));
                    continue;
                }
                int? id = await Guardar("padaria", l.Chave, l.Caixa);
                recibos.Add(new(i, id is null ? 409 : 202, id));
            }
            return Results.Ok(recibos);
        });
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        await Preparar();
        await using var app = Servidor();
        Lotes(app, erro);
        using var http = await Cliente(app);
        Linha[] lote = [new("A", 7), new("B", 0), new("A", 8), new("C", 9)];
        async Task<Destino[]> Enviar()
        {
            using var r = await http.PostAsJsonAsync("/lotes", lote);
            r.EnsureSuccessStatusCode();
            return (await r.Content.ReadFromJsonAsync<Destino[]>())!;
        }
        var recibos = await Enviar();
        Console.WriteLine(string.Join(" ", recibos.Select(r => $"{r.Posicao}={r.Status}")));
        Exigir(recibos.Select(r => r.Status).SequenceEqual([202, 422, 409, 202]) &&
               recibos.Select(r => r.Posicao).SequenceEqual([0, 1, 2, 3]), "recusa escondida");
        var repetidos = await Enviar();
        if (!recibos.SequenceEqual(repetidos)) throw new Exception("efeito repetido");
    }
}
