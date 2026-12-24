using System.Net.Http.Json;
using static Checar;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;

using var lab = new Laboratorio();
var builder = lab.Config;
var identidade = new Identidade();
identidade.Configurar(builder);
var senhaAna = identidade.Cadastrar("ana");
var senhaBia = identidade.Cadastrar("bia");
builder.Services.AddCors(o => o.AddPolicy("painel", p => p
    .WithOrigins("https://painel.exemplo.test").WithMethods("GET").AllowCredentials()));
await using var banco = new Banco();
await banco.Abrir();
builder.Services.AddRateLimiter(o => {
    o.RejectionStatusCode = 429;
    o.AddFixedWindowLimiter("entradas", janela => {
        janela.PermitLimit = 4;
        janela.Window = TimeSpan.FromMinutes(5);
        janela.QueueLimit = 0;
    });
});
await using var app = builder.Build();
app.UseCors("painel");
app.UseAuthentication();
app.UseAuthorization();
var provedor = app.Services.GetRequiredService<IDataProtectionProvider>();
await using var objetos = new Objetos(provedor);
await objetos.Abrir();
app.UseRateLimiter();
var negacoes = 0;
app.Use(async (c, proximo) => {
    await proximo();
    if (c.Response.StatusCode == 404 && c.Request.Path.StartsWithSegments("/documentos"))
        Interlocked.Increment(ref negacoes);
});
app.MapGet("/pronto", () => Results.NoContent());
app.MapGet("/ficha", (HttpContext c, IAntiforgery a) => Results.Text(a.GetAndStoreTokens(c).RequestToken!));
var entrar = app.MapPost("/entrar", identidade.Entrar).AddEndpointFilter(Identidade.Origem);
app.MapGet("/quem", (HttpContext c) => Results.Text(c.User.Identity!.Name!)).RequireAuthorization();
app.MapPost("/confirmar", () => Results.NoContent())
    .RequireAuthorization().AddEndpointFilter(Identidade.Origem);
app.MapPost("/validar", (Recibo r) => r.Aceitavel() ? Results.NoContent() : Results.UnprocessableEntity())
    .RequireAuthorization().AddEndpointFilter(Identidade.Origem);
app.MapGet("/documentos/{codigo:guid}", async Task<IResult> (Guid codigo, HttpContext c) => {
    var titulo = await banco.Titulo(codigo, c.User.Identity!.Name!);
    if (titulo == null) return Results.NotFound();
    var conteudo = System.Text.Encoding.UTF8.GetBytes(await objetos.Ler(codigo));
    c.Response.Headers["X-Content-Type-Options"] = "nosniff";
    c.Response.Headers.CacheControl = "private, no-store";
    return Results.File(conteudo, "text/plain; charset=utf-8", "recibo.txt");
}).RequireAuthorization();
entrar.RequireRateLimiting("entradas");
var deposito = new Deposito(banco, objetos);
app.MapPost("/documentos", deposito.Enviar)
    .RequireAuthorization().AddEndpointFilter(Identidade.Origem);
await app.StartAsync();
try
{
    using var ana = lab.Cliente();
    using var bia = lab.Cliente();
    await Http(ana, "GET", "/pronto", 204, "pulso");
    await Http(bia, "GET", "/quem", 401, "anonima");
    var inicial = await Http(bia, "GET", "/ficha", 200, "antes");
    await Http(bia, "POST", "/entrar", 401, "credencial", """{"nome":"bia","senha":"outra"}""", inicial);
    var ta = await Identidade.Login(ana, "ana", senhaAna);
    var tb = await Identidade.Login(bia, "bia", senhaBia);
    Exigir(await Http(ana, "GET", "/quem", 200, "ana") == "ana", "sessao");
    Exigir(await Http(bia, "GET", "/quem", 200, "bia") == "bia", "sessao bia");
    await Http(ana, "POST", "/confirmar", 400, "sem ficha");
    await Http(ana, "POST", "/confirmar", 400, "ficha trocada", token: tb);
    await Http(ana, "POST", "/confirmar", 204, "confirmacao", token: ta);
    foreach (var origem in new[] { "https://painel.exemplo.test", "https://outro.exemplo.test" })
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/quem");
        req.Headers.Add("Origin", origem);
        using var r = await ana.SendAsync(req);
        Exigir(r.IsSuccessStatusCode, "cliente direto");
        var permitido = origem == "https://painel.exemplo.test";
        var presente = r.Headers.TryGetValues("Access-Control-Allow-Origin", out var lista);
        Exigir(permitido ? presente && lista!.Single() == origem : !presente, "origem");
    }
    var bom = """{"titulo":"D'Ávila","texto":"lote 31 recebido"}""";
    var extra = """{"titulo":"via","texto":"copia","dona":"bia"}""";
    var remoto = """{"titulo":"via","texto":"copia","url":"https://exemplo.test"}""";
    string Corpo(int n) => System.Text.Json.JsonSerializer.Serialize(new Recibo("via", new string('á', n)));
    await Http(ana, "POST", "/validar", 204, "exato", Corpo(512), ta);
    await Http(ana, "POST", "/validar", 422, "bytes", Corpo(513), ta);
    var umAMais = System.Text.Json.JsonSerializer.Serialize(new Recibo("via", new string('á', 512) + "a"));
    await Http(ana, "POST", "/validar", 422, "byte excedente", umAMais, ta);
    await Http(ana, "POST", "/validar", 400, "campo", extra, ta);
    var duplo = """{"titulo":"via","texto":"lote 31","texto":"lote 32"}""";
    await Http(ana, "POST", "/validar", 400, "texto duplo", duplo, ta);
    await Http(ana, "POST", "/validar", 400, "url", remoto, ta);
    await Http(ana, "POST", "/validar", 413, "transporte", Corpo(17000), ta);
    await Http(ana, "POST", "/validar", 204, "titulo literal", bom, ta);
    var id = Guid.NewGuid();
    await using (var conexao = await banco.Fonte.OpenConnectionAsync())
    await using (var tx = await conexao.BeginTransactionAsync())
    {
        await Banco.Registrar(conexao, id, "ana", "D'Ávila");
        Exigir(await banco.Titulo(id, "ana") == null, "ainda privado");
        await tx.CommitAsync();
    }
    Exigir(await banco.Titulo(id, "ana") == "D'Ávila", "titulo");
    Exigir(await banco.Titulo(id, "bia") == null, "escopo SQL");
    Exigir(await banco.Contar() == (1L, 0L), "uma linha");
    await objetos.Gravar(id, "lote 31 recebido");
    var bruto = await objetos.Bruto(id);
    Exigir(!bruto.Contains("lote 31 recebido"), "objeto opaco");
    Exigir(await objetos.Ler(id) == "lote 31 recebido", "objeto recuperado");
    try
    {
        provedor.CreateProtector("Cofre.OutraFinalidade").Unprotect(bruto);
        Exigir(false, "finalidade");
    }
    catch (System.Security.Cryptography.CryptographicException) { }
    Exigir(await objetos.Contar() == 1, "balde");
    using var anonima = lab.Cliente();
    var rota = $"/documentos/{id}";
    await Http(anonima, "GET", rota, 401, "sem sessao");
    var alheio = await Http(bia, "GET", rota, 404, "outra pessoa");
    var ausente = await Http(bia, "GET", $"/documentos/{Guid.NewGuid()}", 404, "ausente");
    Exigir(alheio == ausente && alheio.Length == 0, "mesma resposta");
    using var leitura = await ana.GetAsync(rota);
    Exigir(leitura.StatusCode == System.Net.HttpStatusCode.OK && await leitura.Content.ReadAsStringAsync() == "lote 31 recebido", "leitura");
    Exigir(leitura.Content.Headers.ContentType?.MediaType == "text/plain" &&
        leitura.Content.Headers.ContentDisposition?.DispositionType == "attachment" &&
        leitura.Headers.TryGetValues("X-Content-Type-Options", out var opcoes) &&
        opcoes.SequenceEqual(new[] { "nosniff" }) &&
        leitura.Headers.CacheControl is { Private: true, NoStore: true }, "saida");
    await Http(ana, "POST", "/documentos", 400, "campo gravacao", extra, ta);
    await Http(ana, "POST", "/documentos", 400, "texto duplo gravacao", duplo, ta);
    await Http(ana, "POST", "/documentos", 400, "origem gravacao", bom);
    await Http(ana, "POST", "/documentos", 422, "tamanho gravacao", Corpo(513), ta);
    await Http(ana, "POST", "/documentos", 422, "byte excedente gravacao", umAMais, ta);
    Exigir(await banco.Contar() == (1L, 0L) && await objetos.Contar() == 1, "recusas");
    async Task<(int Status, Guid Id, string Texto)> Disputar(string texto)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "/documentos");
        req.Headers.Add("X-Cofre", ta);
        req.Content = JsonContent.Create(new Recibo("segunda via", texto));
        using var r = await ana.SendAsync(req);
        var recebido = (int)r.StatusCode == 201
            ? await r.Content.ReadFromJsonAsync<Guid>() : Guid.Empty;
        return ((int)r.StatusCode, recebido, texto);
    }
    var disputa = await Task.WhenAll(Disputar("entrega da manhã"), Disputar("entrega da tarde"));
    Exigir(disputa.Select(x => x.Status).Order().SequenceEqual(new[] { 201, 409 }), "ultima vaga");
    var vencedor = disputa.Single(x => x.Status == 201);
    Exigir(vencedor.Id != Guid.Empty && vencedor.Id != id &&
        await banco.Titulo(vencedor.Id, "ana") == "segunda via", "id do vencedor");
    Exigir(await Http(ana, "GET", $"/documentos/{vencedor.Id}", 200, "segunda via")
        == vencedor.Texto, "conteudo do vencedor");
    await Http(ana, "POST", "/documentos", 409, "cota", bom, ta);
    Exigir(await banco.Contar() == (2L, 1L) && await objetos.Contar() == 2, "depois da cota");
    var passe = await Http(anonima, "GET", "/ficha", 200, "passe");
    var erro = """{"nome":"bia","senha":"incorreta"}""";
    await Http(anonima, "POST", "/entrar", 401, "quarta", erro, passe);
    await Http(anonima, "POST", "/entrar", 429, "quinta", erro, passe);
    var gestor = app.Services.GetRequiredService<Microsoft.AspNetCore.DataProtection.KeyManagement.IKeyManager>();
    var agora = DateTimeOffset.UtcNow;
    var antes = gestor.GetAllKeys().Count;
    var nova = gestor.CreateNewKey(agora, agora.AddDays(90));
    Exigir(gestor.GetAllKeys().Count == antes + 1 && !nova.IsRevoked, "rotacao");
    var anel = new DirectoryInfo("/chaves");
    var segundo = DataProtectionProvider.Create(anel, o => o.SetApplicationName("Cofre.Lab"));
    var acesso = segundo.CreateProtector("Cofre.Recibo.v1", id.ToString("N"));
    Exigir(acesso.Unprotect(bruto) == "lote 31 recebido", "chave anterior");
    var depois = acesso.Protect("novo lote");
    Exigir(provedor.CreateProtector("Cofre.Recibo.v1", id.ToString("N")).Unprotect(depois) == "novo lote", "nova escrita");
    var novaSenha = identidade.Renovar("ana");
    Exigir(!identidade.Conferir("ana", senhaAna) && identidade.Conferir("ana", novaSenha), "senha renovada");
    Exigir(await Http(ana, "GET", rota, 200, "sessao anterior") == "lote 31 recebido", "rotacao e sessao");
    Exigir(negacoes == 2, "negacoes");
    var textoBia = """{"titulo":"nota","texto":"<tabela> e recibo"}""";
    async Task<HashSet<Guid>> Documentos()
    {
        await using var consulta = banco.Fonte.CreateCommand("SELECT id FROM documentos");
        await using var leitor = await consulta.ExecuteReaderAsync();
        var ids = new HashSet<Guid>();
        while (await leitor.ReadAsync()) ids.Add(leitor.GetGuid(0));
        return ids;
    }
    var originais = await Documentos();
    Exigir(originais.SetEquals(new[] { id, vencedor.Id }) &&
        originais.SetEquals(await objetos.Identificadores()), "inventario inicial");
    var trocados = new HashSet<Guid>(originais);
    trocados.Remove(id);
    trocados.Add(Guid.Empty);
    Exigir(trocados.Count == originais.Count && !originais.SetEquals(trocados), "mesmo total");

    // O mesmo bloqueio de Ana deve suspender só o envio de Ana.
    await using (var guarda = await banco.Fonte.OpenConnectionAsync())
    await using (var tx = await guarda.BeginTransactionAsync())
    {
        await using var fechar = new Npgsql.NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(hashtext('ana'))", guarda);
        await fechar.ExecuteNonQueryAsync();
        var pendente = Http(ana, "POST", "/documentos", 409, "cota apos espera", bom, ta);
        try
        {
            await using var fiscal = banco.Fonte.CreateCommand("""
                SELECT EXISTS (SELECT FROM pg_stat_activity
                  WHERE datname=current_database() AND usename=current_user
                  AND wait_event_type='Lock' AND $1=ANY(pg_blocking_pids(pid)))
                """);
            fiscal.Parameters.AddWithValue(guarda.ProcessID);
            var prazo = System.Diagnostics.Stopwatch.StartNew();
            bool esperou = false;
            while (!pendente.IsCompleted && prazo.Elapsed < TimeSpan.FromSeconds(5))
            {
                if ((bool)(await fiscal.ExecuteScalarAsync())!) { esperou = true; break; }
                await Task.Delay(20);
            }
            Exigir(esperou, "espera individual");
            deposito.SimularInterrupcao = true;
            await Http(bia, "POST", "/documentos", 503, "falha conhecida", textoBia, tb)
                .WaitAsync(TimeSpan.FromSeconds(10));
            Exigir(!pendente.IsCompleted, "cotas independentes");
        }
        finally
        {
            deposito.SimularInterrupcao = false;
            await tx.RollbackAsync();
            await pendente;
        }
    }
    Console.WriteLine("Ana esperou, Bia chegou ao ponto de compensação");
    Exigir(await banco.Contar() == (2L, 1L) && await objetos.Contar() == 2, "compensacao");

    Exigir(originais.SetEquals(await Documentos()) &&
        originais.SetEquals(await objetos.Identificadores()), "mesmos dois documentos");
    async Task ConferirViasDeAna(string etapa)
    {
        Exigir(await objetos.Ler(id) == "lote 31 recebido" &&
            await objetos.Ler(vencedor.Id) == vencedor.Texto &&
            await banco.Titulo(id, "ana") == "D'Ávila" &&
            await banco.Titulo(vencedor.Id, "ana") == "segunda via", "vias preservadas " + etapa);
    }
    await ConferirViasDeAna("compensacao");
    var resposta = await Http(bia, "POST", "/documentos", 201, "retomada", textoBia, tb);
    Exigir(await banco.Contar() == (3L, 2L) && await objetos.Contar() == 3, "aceite de bia");
    var novo = System.Text.Json.JsonSerializer.Deserialize<Guid>(resposta);

    var finais = new HashSet<Guid>(originais) { novo };
    Exigir(finais.Count == 3 && finais.SetEquals(await Documentos()) &&
        finais.SetEquals(await objetos.Identificadores()), "tres documentos esperados");
    await ConferirViasDeAna("retomada");
    var caminho = $"/documentos/{novo}";
    Exigir(await Http(bia, "GET", caminho, 200, "propria via") == "<tabela> e recibo", "texto fiel");
    await Http(ana, "GET", caminho, 404, "inverso");
    Exigir(negacoes == 3 && await banco.Contar() == (3L, 2L) && await objetos.Contar() == 3, "inventario final");
    await using var auditoria = banco.Fonte.CreateCommand("""
        SELECT count(*) FROM trilha t JOIN documentos d USING (id)
        WHERE t.pessoa=d.dona AND t.acao='aceito' AND t.id<>$1
        """);
    auditoria.Parameters.AddWithValue(id);
    Exigir((long)(await auditoria.ExecuteScalarAsync())! == 2, "auditoria");
    Exigir(await banco.Titulo(novo, "bia") == "nota" && await objetos.Ler(novo) == "<tabela> e recibo", "paridade");
    Console.WriteLine("OK 10 · 503, recuperação, três documentos, três objetos, dois eventos e três 404");
}
catch (InvalidOperationException e) when (e.Message.StartsWith("regra "))
{
    Console.Error.WriteLine(e.Message);
    return 42;
}
finally { await app.StopAsync(); }
return 0;
