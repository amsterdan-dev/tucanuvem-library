global using System.Net;
global using System.Net.Http.Json;
global using Microsoft.AspNetCore.Mvc.Testing;
global using Microsoft.EntityFrameworkCore;
global using Microsoft.Extensions.DependencyInjection;
using System.Text.RegularExpressions;

public partial class Fluxo
{
    public static bool Ativo => Environment.GetEnvironmentVariable("RESMA_ENSAIO") == "sim" &&
        Environment.GetEnvironmentVariable("ConnectionStrings__Banco") is string conexao &&
        new Npgsql.NpgsqlConnectionStringBuilder(conexao).Database == "provas";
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
        Assert.Equal("provas", db.Database.GetDbConnection().Database);
        await db.Database.MigrateAsync(ct);
        await Vagas(db);
        await Sessao.Preparar(app.Services, true);
        using var a = await Entrar(app, "Clara");
        using var b = await Entrar(app, "Bia");
        using var n = await Entrar(app, "Nara");
        foreach (var modo in new[] { "vetor", "ambas" })
        {
            var consulta = "/catalogo?comprador=Ip%C3%AA&q=P90-R&unidade=resma&modo=" + modo;
            Assert.Empty((await a.GetFromJsonAsync<string[]>(consulta + "&gramas=75", ct))!);
            Assert.Equal("P90-R", Assert.Single(
                (await a.GetFromJsonAsync<string[]>(consulta + "&gramas=90", ct))!));
        }
        const string url = "/orcamentos/7";
        var p = new Pedido("Ipê", ["Três resmas e duas caixas de canetas. Chega sexta?"],
            [new(1, "P75-R", 3), new(2, "AZ-C", 2)]);
        Assert.Equal(HttpStatusCode.Created,
            (await a.PostAsJsonAsync("/orcamentos?numero=7", p, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync(url, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await n.PostAsync(url+"/sugestoes", null, ct)).StatusCode);
        Assert.Equal(428, (int)(await a.PutAsJsonAsync(url, p, ct)).StatusCode);
        var tag = (await a.GetAsync(url, ct)).Headers.ETag!;
        var atrasada = await db.Fichas.SingleAsync(ct);
        a.DefaultRequestHeaders.IfMatch.Add(tag);
        p = p with { Bairro = "Centro", Completo = true };
        Assert.True((await a.PutAsJsonAsync(url, p, ct)).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await a.PutAsJsonAsync(url, p, ct)).StatusCode);
        atrasada.Revisao++;
        atrasada.Dados = System.Text.Json.JsonSerializer.Serialize(p with { Comprador = "Cedro" });
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync(ct));
        db.ChangeTracker.Clear();
        Assert.Equal("Ipê", (await db.Fichas.AsNoTracking().SingleAsync(ct)).Ler().Comprador);
        Assert.Equal(2, (await db.Fichas.AsNoTracking().SingleAsync(ct)).Revisao);
        Assert.Equal(HttpStatusCode.PreconditionFailed,
            (await a.PostAsync(url + "/sugestoes", null, ct)).StatusCode);
        a.DefaultRequestHeaders.IfMatch.Clear();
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
        var inicioRegistro = DateTimeOffset.UtcNow.AddMilliseconds(-1);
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
        var evento = await conferir.Set<Evento>().SingleAsync(e => e.Acao == "Aprovação", ct);
        Assert.Equal(tempo.Agora.ToUniversalTime(), gravado.Em);
        Assert.InRange(evento.Em, inicioRegistro, DateTimeOffset.UtcNow);
        Assert.Equal(gravado.Revisao, evento.Revisao);
        foreach (var caminho in new[] { "/sugestoes", "/respostas" })
            Assert.Equal(HttpStatusCode.PreconditionFailed,
                (await a.PostAsync(url + caminho, null, ct)).StatusCode);
        Assert.False(await conferir.Set<Evento>().AnyAsync(e =>
            e.Ficha == 7 && e.Acao.StartsWith("Sugestão"), ct));
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync(url + "/historico", ct)).StatusCode);
        var historia = await a.GetStringAsync(url + "/historico", ct);
        using var trilha = System.Text.Json.JsonDocument.Parse(historia);
        var ultimo = trilha.RootElement.GetProperty("eventos").EnumerateArray().Last();
        Assert.Equal(evento.Id, ultimo.GetProperty("id").GetGuid());
        Assert.Contains(gravado.Id.ToString(), historia);
        Assert.DoesNotContain("Chega sexta", historia);
        Assert.Equal(gravado.Id, recuperado!.Id);
        tempo.Estudo = Precos.Troca.AddMinutes(-1);
        var tela = await a.GetStringAsync("/mesa?id=7", ct);
        Assert.Contains("R$ 141,00", tela);
        Assert.DoesNotContain("R$ 138,00", tela);
        Assert.DoesNotContain("id=\"aprovar\"", tela);
        Assert.Empty(eco.Entradas);
        await Caixa(a, ct);
        a.DefaultRequestHeaders.IfMatch.Clear();
        Assert.Single(eco.Entradas);
        await Disputa(app, a, tempo, ct);
        await DuranteLeitura(app, a, eco, db, ct);
        Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync(aprovar,
            novo with { Documento = velho.Documento }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync(aprovar,
            novo with { Chave = Guid.NewGuid() }, ct)).StatusCode);
    }
}
