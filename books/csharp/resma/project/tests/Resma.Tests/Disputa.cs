using System.Text.Json;
using Microsoft.AspNetCore.Http;

public partial class Fluxo
{
    static async Task DuranteLeitura(WebApplicationFactory<Program> app, HttpClient clara,
        Eco eco, ResmaDb db, CancellationToken ct)
    {
        using var davi = await Entrar(app, "Davi");
        foreach (var (id, caminho) in new[] { (58, "sugestoes"), (59, "respostas") })
        {
            var p = new Pedido("Ipê", ["dez resmas"], [new(1,"P75-R",10)], "Centro", true);
            var url = "/orcamentos/" + id;
            (await clara.PostAsJsonAsync("/orcamentos?numero=" + id, p, ct)).EnsureSuccessStatusCode();
            var chegou = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var soltar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            eco.AntesDeResponder = t => { chegou.SetResult(); return soltar.Task.WaitAsync(t); };
            var leitura = clara.PostAsync(url + "/" + caminho, null, ct);
            try
            {
                await chegou.Task.WaitAsync(TimeSpan.FromSeconds(8), ct);
                davi.DefaultRequestHeaders.IfMatch.Clear();
                davi.DefaultRequestHeaders.IfMatch.Add((await davi.GetAsync(url, ct)).Headers.ETag!);
                (await davi.PutAsJsonAsync(url, p with { Bairro = "Sul" }, ct)).EnsureSuccessStatusCode();
            }
            finally { eco.AntesDeResponder = null; soltar.TrySetResult(); }
            Assert.Equal(HttpStatusCode.PreconditionFailed, (await leitura).StatusCode);
            Assert.False(await db.Set<Evento>().AnyAsync(e => e.Ficha == id &&
                e.Acao.StartsWith("Sugestão"), ct));
        }
    }

    static async Task Disputa(WebApplicationFactory<Program> app, HttpClient a, Relogio tempo,
        CancellationToken ct)
    {
        const int numero = 57;
        var pedido = new Pedido("Ipê", ["Dois pacotes"], [new(1,"P75-R",2)], " centro ", true);
        (await a.PostAsJsonAsync("/orcamentos?numero=57", pedido, ct)).EnsureSuccessStatusCode();
        async Task<Aceite> Intencao()
        {
            var r = await a.PostAsync("/orcamentos/57/revisoes?revisao=1", null, ct);
            r.EnsureSuccessStatusCode();
            var d = await r.Content.ReadFromJsonAsync<JsonElement>(ct);
            return new(d.GetProperty("id").GetGuid(), d.GetProperty("chave").GetGuid());
        }
        var primeira = await Intencao();
        var segunda = await Intencao();
        using var c1 = app.Services.CreateScope();
        using var c2 = app.Services.CreateScope();
        using var c3 = app.Services.CreateScope();
        var db1 = c1.ServiceProvider.GetRequiredService<ResmaDb>();
        var db2 = c2.ServiceProvider.GetRequiredService<ResmaDb>();
        var prova = c3.ServiceProvider.GetRequiredService<ResmaDb>();
        var clara = new Sessao { Pessoa = await db1.Users.SingleAsync(u => u.UserName == "Clara",ct) };
        var davi = new Sessao { Pessoa = await db2.Users.SingleAsync(u => u.UserName == "Davi",ct) };
        await db1.Database.OpenConnectionAsync(ct);
        await db2.Database.OpenConnectionAsync(ct);
        var pid1 = ((Npgsql.NpgsqlConnection)db1.Database.GetDbConnection()).ProcessID;
        var pid2 = ((Npgsql.NpgsqlConnection)db2.Database.GetDbConnection()).ProcessID;
        var dentro = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var liberar = new ManualResetEventSlim();
        var uma = Task.Run(() => Aprovar.Decidir(numero, primeira, db1, clara, tempo, () =>
        {
            dentro.SetResult();
            if (!liberar.Wait(TimeSpan.FromSeconds(15),ct)) throw new TimeoutException();
        }), ct);
        await dentro.Task.WaitAsync(TimeSpan.FromSeconds(15),ct);
        var outra = Aprovar.Decidir(numero, segunda, db2, davi, tempo);
        try
        {
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limite.CancelAfter(TimeSpan.FromSeconds(10));
            while (!await prova.Database.SqlQuery<bool>(
                $"SELECT {pid1} = ANY(pg_blocking_pids({pid2})) AS \"Value\"").SingleAsync(limite.Token))
            {
                Assert.False(outra.IsCompleted);
                await Task.Delay(20, limite.Token);
            }
        }
        finally { liberar.Set(); }
        Assert.Equal(201, ((IStatusCodeHttpResult)await uma).StatusCode);
        Assert.Equal(409, ((IStatusCodeHttpResult)await outra).StatusCode);
        var unico = await prova.Set<Recibo>().SingleAsync(r => r.Ficha == numero,ct);
        Assert.Equal(primeira.Documento, unico.Documento);
        Assert.Equal(clara.Pessoa.Id, unico.Autor);
    }
}
