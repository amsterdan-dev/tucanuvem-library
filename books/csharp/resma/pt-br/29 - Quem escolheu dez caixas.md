# 29. Quem escolheu dez caixas?

A escola reclamou que o vendedor ofereceu dez caixas. O comprovante diz uma. Se você guardar só o comprovante, consegue dizer se a sugestão errada chegou a aparecer? Se guardar toda a conversa em cada log, quem mais ganhará acesso a ela?

## Três destinatários

Clara precisa do histórico comercial. A equipe técnica precisa de duração e classe de falha. A avaliação usa as mensagens fictícias rotuladas. Vamos guardar no histórico da empresa as quantidades sugeridas, a revisão de origem e os códigos escolhidos. O texto integral continua na ficha. O histórico resumido não permite recompor palavras apagadas. Ele também não prova que alguém leu uma sugestão só porque ela foi produzida.

Imagine que Clara leia os eventos e, antes de pedir o comprovante, Davi termine uma aprovação. Sem uma visão comum, a resposta pode trazer o recibo sem o evento correspondente. Uma transação curta em `RepeatableRead` mantém a mesma visão nas consultas. O recibo guarda o instante comercial, simulado em aula. A linha do tempo usa o relógio do servidor em todos os eventos. Dentro de uma revisão a aprovação encerra a sequência, mesmo se dois registros empatarem no tempo. A lista da API vai do mais antigo ao mais novo e a mesa a apresenta na ordem inversa. O ID desempata horários iguais de forma estável, sem provar qual transação terminou primeiro.

**Arquivo `src/Resma.Web/Comercial/Historico.cs`**

```csharp
public static class Historico
{
    public static Evento Registrar(Sessao s, int id, int revisao, string acao) =>
        new(Guid.NewGuid(), s.Empresa, id, revisao, s.Pessoa.Id, DateTimeOffset.UtcNow, acao);

    public static async Task<IResult> Ler(int id, ResmaDb db, Sessao s)
    {
        await using var leitura = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.RepeatableRead);
        if (!await db.Fichas.AnyAsync(f => f.Empresa == s.Empresa && f.Id == id))
            return Results.NotFound();
        var eventos = await db.Set<Evento>().Where(e => e.Empresa == s.Empresa && e.Ficha == id)
            .OrderBy(e => e.Revisao).ThenBy(e => e.Acao == "Aprovação").ThenBy(e => e.Em).ThenBy(e => e.Id)
            .Select(e => new { e.Id, e.Empresa, e.Ficha, e.Revisao, e.Autor, e.Em, e.Acao,
                nome = db.Users.Where(u => u.Empresa == s.Empresa && u.Id == e.Autor)
                    .Select(u => u.UserName).FirstOrDefault() })
            .ToArrayAsync();
        var recibo = await db.Set<Recibo>().SingleOrDefaultAsync(r => r.Empresa == s.Empresa && r.Ficha == id);
        await leitura.CommitAsync();
        return Results.Ok(new { eventos, recibo });
    }
}
```

O identificador de autoria continua no evento. Para a tela buscamos o nome pela mesma empresa e pelo identificador. Se o cadastro mudou, o nome atual pode diferir do usado no dia. Se o vínculo acabou, a interface vai indicar a indisponibilidade, preservando a ação.

A hora de gravação de cada evento deve usar o mesmo relógio de registro. A simulação de março pertence à proposta comercial. Se misturarmos os dois tempos, um evento de hoje pode aparecer depois de um compromisso futuro.

**Em `src/Resma.Web/Comercial/Aprovar.cs`, substitua**

```csharp
        db.Add(new Evento(Guid.NewGuid(), s.Empresa, id, f.Revisao, autor, recibo.Em, "Aprovação"));
```

**Por**

```csharp
        db.Add(Historico.Registrar(s, id, f.Revisao, "Aprovação"));
```

**Em `src/Resma.Web/Comercial/Edicao.cs`, substitua**

```csharp
        try { await db.SaveChangesAsync(); }
```

**Por**

```csharp
        var escolhas = string.Join(", ", p.Itens.Select(i => $"{i.Numero} {i.Codigo} × {i.Quantidade}"));
        db.Add(Historico.Registrar(s, id, f?.Revisao ?? 1, "Edição " + escolhas));
        try { await db.SaveChangesAsync(); }
```

**Em `src/Resma.Web/Leitura/Conjunto.cs`, substitua**

```csharp
    public async Task<object> Ler(string[] mensagens, CancellationToken ct)
```

**Por**

```csharp
    public string Resumo { get; private set; } = "incompleta";
    public async Task<object> Ler(string[] mensagens, CancellationToken ct)
```

**Em `src/Resma.Web/Leitura/Conjunto.cs`, substitua**

```csharp
        return new { itens = v.Itens.Select(i => new {
```

**Por**

```csharp
        Resumo = string.Join(", ", v.Itens.Select(i => $"{i.Quantidade} {i.Unidade}"));
        return new { itens = v.Itens.Select(i => new {
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
        app.MapPost("/orcamentos/{id:int}/revisoes", Revisar.Criar);
```

**Por**

```csharp
        app.MapGet("/orcamentos/{id:int}/historico", Historico.Ler);
        app.MapPost("/orcamentos/{id:int}/revisoes", Revisar.Criar);
```

A resposta está pronta. Entre a última conferência da versão e a gravação do evento, uma aprovação ainda poderia encerrar a ficha. Faça a releitura com o bloqueio de linha do capítulo 27 e salve dentro da mesma transação curta. Se a aprovação ganhou, descarte o resultado com 412. Se a sugestão ganhou, a aprovação aguarda o registro dela. Nenhum bloqueio fica aberto esperando a IA.

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            if (!await db.Fichas.AsNoTracking().AnyAsync(x =>
                x.Empresa == s.Empresa && x.Id == id && x.Revisao == f.Revisao, ct))
                return Results.StatusCode(412);
            return Results.Ok(new { f.Revisao, resultado });
```

**Por**

```csharp
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var linhas = await db.Fichas.FromSqlInterpolated(
                $"SELECT * FROM \"Fichas\" WHERE \"Empresa\" = {s.Empresa} AND \"Id\" = {id} FOR UPDATE")
                .AsNoTracking().ToListAsync(ct);
            var atual = linhas.SingleOrDefault();
            if (atual == null || atual.Aprovada || atual.Revisao != f.Revisao)
                return Results.StatusCode(412);
            db.Add(Historico.Registrar(s, id, f.Revisao, "Sugestão qwen3:0.6b / itens-v1 " + leitor.Resumo));
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.Ok(new { f.Revisao, resultado });
```

**Em `src/Resma.Web/Pages/Mesa.cshtml`, substitua**

```cshtml
<pre role="status" id="proposta"></pre>
```

**Por**

```cshtml
<button id="historico">Histórico da ficha</button>
<pre role="status" id="proposta"></pre>
```

**Em `src/Resma.Web/wwwroot/mesa.js`, substitua**

```javascript
const versao = Number(form.elements.revisao.value)
```

**Por**

```javascript
const versao = Number(form.elements.revisao.value)
document.querySelector("#historico").onclick = async () => {
  const r = await api(raiz + "/historico")
  if (!r.ok) { painel.textContent = "Histórico indisponível."; return }
  const {eventos, recibo} = await r.json()
  painel.textContent = eventos.toReversed().map(e =>
    "Revisão " + e.revisao + " · " + e.acao + " · " + (e.nome ?? "Usuário indisponível")).join("\n")
  if (recibo) painel.textContent += "\nComprovante " + recibo.id + " · " + reais(recibo.total)
}
```

Antes de enviar, alterne entre revisão, histórico e sugestão. O histórico e a sugestão compartilham a área de consulta. O documento permanece na área de aprovação. Confira a quantidade, o preço e a previsão ao lado do botão, inclusive se outra consulta chegar por último.

Vamos comparar os dois relógios. Registre o limite inicial antes das requisições de aprovação. Descontamos um milissegundo porque o PostgreSQL guarda menos casas fracionárias que `DateTimeOffset`. A hora comercial continua presa à tabela de março. A hora do evento deve cair no intervalo real do ensaio.

**Em `tests/Resma.Tests/Fluxo.cs`, substitua**

```csharp
        var largada = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
```

**Por**

```csharp
        var inicioRegistro = DateTimeOffset.UtcNow.AddMilliseconds(-1);
        var largada = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
```

**Em `tests/Resma.Tests/Fluxo.cs`, substitua**

```csharp
        Assert.Equal(14100, gravado.Total);
```

**Por**

```csharp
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
```

Use `./m integrar`. Na bancada, crie a ficha 39 da Aurora com “Uma caixa com dez resmas de A4”. Salve, peça a leitura e anote o que o modelo realmente propôs. A escola confirma 75 g e Centro. Registre a resposta na linha seguinte, escolha P75-C × 1, confira, salve e abra o histórico. Agora compare três situações. Faça uma previsão antes de abrir o histórico em cada uma delas.

| O que aconteceu | O que chega à mesa | O que procurar no histórico |
| --- | --- | --- |
| O separador recebeu uma resposta e recusou seus itens | Aviso “Leitura incompleta” | Sugestão com resumo `incompleta` |
| O modelo ficou fora do ar e a conexão falhou | HTTP 503 a partir do controle de falhas do capítulo 31 | Nenhuma sugestão nova |
| Voltaram dez caixas com uma estrutura válida | Dez caixas para conferir | Sugestão de dez caixas, seguida da edição com uma |

O segundo caso fica para o capítulo 31. Observe o ponto em que o código grava o evento. Sem um resultado da leitura, o fluxo termina antes da gravação. Para provar isso, anote o número de sugestões da ficha, interrompa o modelo naquele exercício, peça a leitura, salve uma edição manual e compare as contagens. A edição deve aparecer. O navegador do próximo capítulo simula uma resposta atrasada. Vamos reproduzir o erro de quantidade no servidor com um dublê.

**Encontre uma lacuna.** Se tirarmos o evento de edição, o comprovante ainda passa no teste de valor. Mas já não conseguimos defender a escolha de uma caixa. Em `./m sql` execute `SELECT "Revisao","Acao" FROM "Evento" WHERE "Empresa"='Aurora' AND "Ficha"=39 ORDER BY "Revisao" DESC, ("Acao"='Aprovação') DESC, "Em" DESC, "Id" DESC;` e compare com o painel. Se a Maré tiver a própria ficha 39, os eventos dela devem ficar de fora. Saia com `\q`. Descarte só os dados fictícios dos ensaios isolados. Qualquer política de retenção de uma operação real exigiria definir finalidade, acesso e prazo com os responsáveis.

## Quando a escola reabre a ficha

Avance a tabela no papel e volte ao dia anterior. Se a tela sempre chamar `Precos.Cotar`, a ficha aprovada mostrará o preço de hoje. O banco terá o recibo certo e a pessoa verá o valor errado. Uma aprovação encerra a edição. Reabra o documento referenciado pelo recibo. A data do retrato também precisa ficar congelada.

**Em `src/Resma.Web/Pages/Mesa.cshtml.cs`, substitua**

```csharp
    public bool Vende => sessao.Pessoa.Vende;
```

**Por**

```csharp
    public bool Vende => sessao.Pessoa.Vende && F?.Aprovada != true;
    public Recibo? Comprovante { get; set; }
    public Retrato? Fixado { get; set; }
```

**Em `src/Resma.Web/Pages/Mesa.cshtml.cs`, substitua**

```csharp
    public Conta? Conta => Precos.Cotar(Empresa, P, Precos.Versao(Agora));
    public Previsao? Estimativa => Prazo.Calcular(Empresa, P.Bairro, Agora);
```

**Por**

```csharp
    public Conta? Conta => Fixado?.Conta ?? Precos.Cotar(Empresa, P, Precos.Versao(Agora));
    public Previsao? Estimativa => Fixado == null ?
        Prazo.Calcular(Empresa, P.Bairro, Agora) : Fixado.Prazo;
```

**Em `src/Resma.Web/Pages/Mesa.cshtml.cs`, substitua**

```csharp
        F = await db.Fichas.FindAsync(Empresa, id);
```

**Por**

```csharp
        F = await db.Fichas.FindAsync(Empresa, id);
        if (F?.Aprovada == true)
        {
            Comprovante = await db.Set<Recibo>().SingleAsync(r => r.Empresa == Empresa && r.Ficha == id);
            var doc = await db.Set<Documento>().SingleAsync(d =>
                d.Empresa == Empresa && d.Ficha == id && d.Id == Comprovante.Documento);
            Fixado = System.Text.Json.JsonSerializer.Deserialize<Retrato>(doc.Corpo)
                ?? throw new InvalidDataException("Retrato ausente");
        }
```

**Em `src/Resma.Web/Pages/Mesa.cshtml`, substitua**

```cshtml
    <strong>Prévia · @(conta.Total / 100m) reais</strong>
```

**Por**

```cshtml
    <strong>@(Model.Fixado == null ? "Prévia" : "Aprovado") · @(conta.Total / 100m) reais</strong>
```

**Em `src/Resma.Web/Pages/Mesa.cshtml`, substitua**

```cshtml
<h2>Se a compra for confirmada agora</h2>
<p>Consulta de @Model.Agora.ToString("dd/MM/yyyy HH:mm zzz"). Atualize antes de responder.</p>
```

**Por**

```cshtml
@if (Model.Comprovante is { } recibo)
{
    <h2>Comprovante @recibo.Id</h2>
    <p>Condições registradas em @recibo.Em.ToString("dd/MM/yyyy HH:mm zzz"). Sem reserva.</p>
}
else
{
    <h2>Se a compra for confirmada agora</h2>
    <p>Consulta de @Model.Agora.ToString("dd/MM/yyyy HH:mm zzz"). Atualize antes de responder.</p>
}
```

**Em `tests/Resma.Tests/Fluxo.cs`, substitua**

```csharp
        Assert.Equal(gravado.Id, recuperado!.Id);
```

**Por**

```csharp
        Assert.Equal(gravado.Id, recuperado!.Id);
        tempo.Estudo = Precos.Troca.AddMinutes(-1);
        var tela = await a.GetStringAsync("/mesa?id=7", ct);
        Assert.Contains("141 reais", tela);
        Assert.DoesNotContain("138 reais", tela);
        Assert.DoesNotContain("id=\"aprovar\"", tela);
```

O teste retrocede o relógio artificial depois da aprovação. Confira que o valor de 141 reais continua na página mesmo quando a tabela em vigor calcularia 138. Se retirar `Fixado?.Conta ??` da propriedade de leitura, só verificar a tabela de recibos deixaria a falha escapar. Restaure e repita a integração.

## A contraprova que a gravação final esconde

Uma IA real pode acertar a caixa justo quando você tenta demonstrar o erro. Vamos substituir o cliente apenas na aplicação de teste. A última inscrição do mesmo contrato atende às resoluções individuais. Mantenha o original separado para que o teste não transforme o cliente de estudo em simulação.

**Em `tests/Resma.Tests/Fluxo.cs`, substitua**

```csharp
        await using var app = new WebApplicationFactory<Program>();
```

**Por**

```csharp
        using var eco = new Eco("""
            {"Itens":[{"Descricao":"papel","Quantidade":10,"Unidade":"caixa",
            "ConteudoInformado":null,"Gramatura":null,"Trecho":"dez resmas"}],"Perguntas":[]}
            """);
        await using var baseWeb = new WebApplicationFactory<Program>();
        await using var app = baseWeb.WithWebHostBuilder(b =>
            b.ConfigureServices(servicos => servicos.AddSingleton<Microsoft.Extensions.AI.IChatClient>(eco)));
```

Faça Nara tentar a leitura antes do vendedor. O histórico deve ligar a sugestão incorreta à edição que a corrigiu. A prova usa uma caixa, depois duas e três, sem avançar o relógio. A terceira diferença é de uma caixa. Um cálculo que só ordena pelo horário corre o risco de usar a primeira proposta como base.

**Em `tests/Resma.Tests/Fluxo.cs`, substitua**

```csharp
        Assert.DoesNotContain("id=\"aprovar\"", tela);
```

**Por**

```csharp
        Assert.DoesNotContain("id=\"aprovar\"", tela);
        Assert.Empty(eco.Entradas);
        await Caixa(a, ct);
        a.DefaultRequestHeaders.IfMatch.Clear();
        Assert.Single(eco.Entradas);
```

**Arquivo `tests/Resma.Tests/Caixa.cs`**

```csharp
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
```

## Uma ficha, duas pessoas e duas intenções

Até aqui a repetição veio da mesma conta. O bloqueio da pessoa já poderia serializar os pedidos. Para isolar o bloqueio da ficha, use Clara e Davi com documentos distintos. Pause Clara dentro da transação, depois da primeira gravação. Davi precisa esperar pela mesma ficha. Uma terceira conexão observa no PostgreSQL se a primeira está bloqueando a segunda. Um atraso fixo não comprovaria essa relação. Os limites de tempo encerram a prova se o sinal não vier.

**Arquivo `tests/Resma.Tests/Disputa.cs`**

```csharp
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
```

**Em `tests/Resma.Tests/Fluxo.cs`, substitua**

```csharp
        Assert.Single(eco.Entradas);
```

**Por**

```csharp
        Assert.Single(eco.Entradas);
        await Disputa(app, a, tempo, ct);
        await DuranteLeitura(app, a, eco, db, ct);
```

Nas fichas 58 e 59, `chegou` prova que o modelo já recebeu a revisão antiga. Davi altera o bairro e só então `soltar` deixa a resposta voltar. Exija 412 nos dois caminhos e ausência da sugestão descartada no histórico. Se retirar a segunda leitura de revisão, a resposta atrasada passa. Restaure a leitura antes de continuar.

Na ficha 57, confira 201 para Clara e 409 para Davi. Na ficha 39, procure a sugestão de dez caixas na revisão 1 e a correção para uma na revisão 2. Procurar só o código do produto em todo o histórico deixaria passar o desaparecimento dessa correção.

Rode `./m integrar`. A chamada controlada precisa criar um registro de sugestão, e a edição humana precisa aparecer em outro. A linha de teste que procura “10 caixa” falha se você registrar só a última edição. A conferência de `eco.Entradas` também denuncia uma chamada feita antes de verificar o papel de Nara. No teste de tela a seguir vamos controlar o tempo de chegada por outro caminho.

[Sumário](Sum%C3%A1rio.md) · [O atendimento inteiro pelo teclado](30%20-%20O%20atendimento%20inteiro%20pelo%20teclado.md)
