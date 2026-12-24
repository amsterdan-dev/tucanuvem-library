public partial class Fluxo
{
    static async Task Caixa(HttpClient a, CancellationToken ct)
    {
        const string rota = "/orcamentos/39";
        var p = new Pedido("Ipê", ["Uma caixa com dez resmas de A4"], []);
        (await a.PostAsJsonAsync("/orcamentos?numero=39", p, ct)).EnsureSuccessStatusCode();
        (await a.PostAsync(rota+"/sugestoes", null, ct)).EnsureSuccessStatusCode();
        Guid ultima = default;
        for (int n = 1; n <= 3; n++)
        {
            a.DefaultRequestHeaders.IfMatch.Clear();
            a.DefaultRequestHeaders.IfMatch.Add((await a.GetAsync(rota,ct)).Headers.ETag!);
            var confirmado = p with {
                Mensagens = [p.Mensagens[0], $"Confirmo {n} caixa(s), 75 g, Centro."],
                Itens = [new(1,"P75-C",n)], Bairro = "Centro", Completo = true
            };
            (await a.PutAsJsonAsync(rota, confirmado, ct)).EnsureSuccessStatusCode();
            var r = await a.PostAsync(rota + "/revisoes?revisao=" + (n+1), null, ct);
            var foto = await r.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(ct);
            if (n > 1) Assert.Equal(30000, foto.GetProperty("diferenca").GetInt32());
            ultima = foto.GetProperty("id").GetGuid();
        }
        var historico = await a.GetStringAsync(rota+"/historico",ct);
        Assert.Contains("10 caixa", historico);
        Assert.Contains("P75-C", historico);
        Assert.DoesNotContain("dez resmas", historico);
        Assert.NotEqual(Guid.Empty, ultima);
    }
}
