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
        using var dados = System.Text.Json.JsonDocument.Parse(historico);
        var eventos = dados.RootElement.GetProperty("eventos").EnumerateArray().ToArray();
        var sugestao = Assert.Single(eventos, e => e.GetProperty("acao").GetString()!.StartsWith("Sugestão"));
        Assert.Equal(1, sugestao.GetProperty("revisao").GetInt32());
        Assert.Contains("10 caixa", sugestao.GetProperty("acao").GetString());
        for (int i = 1; i <= 3; i++)
        {
            var e = Assert.Single(eventos, x => x.GetProperty("revisao").GetInt32() == i+1);
            Assert.Equal("Edição 1 P75-C × " + i, e.GetProperty("acao").GetString());
            Assert.Equal("Clara", e.GetProperty("nome").GetString());
            Assert.Equal("Aurora", e.GetProperty("empresa").GetString());
            Assert.Equal(39, e.GetProperty("ficha").GetInt32());
        }
        Assert.DoesNotContain("dez resmas", historico);
        Assert.NotEqual(Guid.Empty, ultima);
    }
}
