global using System.Net;
global using System.Net.Http.Json;
global using Microsoft.AspNetCore.Mvc.Testing;
global using Microsoft.EntityFrameworkCore;
global using Microsoft.Extensions.DependencyInjection;
using System.Text.RegularExpressions;

public partial class Fluxo
{
    public static bool Ativo => Environment.GetEnvironmentVariable("ConnectionStrings__Banco")
        ?.Contains("Database=provas") == true;
    static async Task<HttpClient> Entrar(WebApplicationFactory<Program> app, string nome)
    {
        var c = app.CreateClient();
        var pagina = await c.GetStringAsync("/entrar");
        var token = Regex.Match(pagina, "__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)").Groups[1].Value;
        var r = await c.PostAsync("/entrar", new FormUrlEncodedContent(new Dictionary<string,string>
            { ["nome"] = nome, ["__RequestVerificationToken"] = token }));
        r.EnsureSuccessStatusCode();
        var dados = await c.GetFromJsonAsync<System.Text.Json.JsonElement>("/sessao");
        c.DefaultRequestHeaders.Add("X-CSRF", dados.GetProperty("token").GetString());
        return c;
    }

    [Fact(Skip = "Use ./m integrar", SkipUnless = nameof(Ativo))]
    public async Task Turno()
    {
        using var eco = new Eco("""
            {"Itens":[{"Descricao":"papel","Quantidade":10,"Unidade":"caixa",
            "ConteudoInformado":null,"Gramatura":null,"Trecho":"dez resmas"}],"Perguntas":[]}
            """);
        await using var baseWeb = new WebApplicationFactory<Program>();
        await using var app = baseWeb.WithWebHostBuilder(b =>
            b.ConfigureServices(servicos => servicos.AddSingleton<Microsoft.Extensions.AI.IChatClient>(eco)));
        using var escopo = app.Services.CreateScope();
        var ct = TestContext.Current.CancellationToken;
        var db = escopo.ServiceProvider.GetRequiredService<ResmaDb>();
        await db.Database.MigrateAsync(ct);
        await Vagas(db);
        await Sessao.Preparar(app.Services, true);
        using var a = await Entrar(app, "Clara");
        using var b = await Entrar(app, "Bia");
        using var n = await Entrar(app, "Nara");
        const string url = "/orcamentos/7";
        var p = new Pedido("Ipê", ["Três resmas e duas caixas de canetas. Chega sexta?"],
            [new(1, "P75-R", 3), new(2, "AZ-C", 2)]);
        Assert.Equal(HttpStatusCode.Created,
            (await a.PostAsJsonAsync("/orcamentos?numero=7", p, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync(url, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await n.PostAsync(url+"/sugestoes", null, ct)).StatusCode);
        Assert.Equal(428, (int)(await a.PutAsJsonAsync(url, p, ct)).StatusCode);
        var tag = (await a.GetAsync(url, ct)).Headers.ETag!;
        a.DefaultRequestHeaders.IfMatch.Add(tag);
        p = p with { Bairro = "Centro", Completo = true };
        Assert.True((await a.PutAsJsonAsync(url, p, ct)).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await a.PutAsJsonAsync(url, p, ct)).StatusCode);
        Assert.Equal(2, (await db.Fichas.AsNoTracking().SingleAsync(ct)).Revisao);
        var tempo = escopo.ServiceProvider.GetRequiredService<Relogio>();
        var revisar = url + "/revisoes?revisao=2";
        var aprovar = url + "/aprovacoes";
        async Task<Guid> DocumentoAtual()
        {
            var r = await a.PostAsync(revisar, null, ct);
            r.EnsureSuccessStatusCode();
            return (await r.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetGuid();
        }
        var velho = new Aceite(await DocumentoAtual(), Guid.NewGuid());
        tempo.Estudo = Precos.Troca.AddMinutes(2);
        Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync(aprovar, velho, ct)).StatusCode);
        var novo = new Aceite(await DocumentoAtual(), Guid.NewGuid());
        var s = new Sessao { Pessoa = await db.Users.SingleAsync(u => u.UserName == "Clara", ct) };
        await Assert.ThrowsAsync<IOException>(() => Aprovar.Decidir(7, novo, db, s, tempo,
            () => throw new IOException("interrupção")));
        using var outro = app.Services.CreateScope();
        var conferir = outro.ServiceProvider.GetRequiredService<ResmaDb>();
        Assert.Empty(await conferir.Set<Recibo>().ToArrayAsync(ct));
        Assert.False((await conferir.Fichas.AsNoTracking().SingleAsync(ct)).Aprovada);
        var largada = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<HttpResponseMessage> Enviar()
        {
            await largada.Task;
            return await a.PostAsJsonAsync(aprovar, novo, ct);
        }
        var chamadas = new[] { Enviar(), Enviar() };
        largada.SetResult();
        var respostas = await Task.WhenAll(chamadas);
        var criada = Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.Created);
        criada.Dispose();
        var repetida = Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.OK);
        var recuperado = await repetida.Content.ReadFromJsonAsync<Recibo>(ct);
        var gravado = await conferir.Set<Recibo>().SingleAsync(ct);
        Assert.Equal(14100, gravado.Total);
        Assert.Equal(1, await conferir.Set<Evento>().CountAsync(e => e.Acao == "Aprovação", ct));
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync(url + "/historico", ct)).StatusCode);
        var historia = await a.GetStringAsync(url + "/historico", ct);
        Assert.Contains(gravado.Id.ToString(), historia);
        Assert.DoesNotContain("Chega sexta", historia);
        Assert.Equal(gravado.Id, recuperado!.Id);
        tempo.Estudo = Precos.Troca.AddMinutes(-1);
        var tela = await a.GetStringAsync("/mesa?id=7", ct);
        Assert.Contains("141 reais", tela);
        Assert.DoesNotContain("138 reais", tela);
        Assert.DoesNotContain("id=\"aprovar\"", tela);
        Assert.Empty(eco.Entradas);
        await Caixa(a, ct);
        Assert.Single(eco.Entradas);
        Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync(aprovar,
            novo with { Documento = velho.Documento }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync(aprovar,
            novo with { Chave = Guid.NewGuid() }, ct)).StatusCode);
    }
}
