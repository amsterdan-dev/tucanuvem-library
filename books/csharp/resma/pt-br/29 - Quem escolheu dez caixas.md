# 29. Quem escolheu dez caixas?

A escola reclamou que o vendedor ofereceu dez caixas. O comprovante diz uma. Se você guardar só o comprovante, consegue dizer se a sugestão errada chegou a aparecer? Se guardar toda a conversa em cada log, quem mais ganhará acesso a ela?

## Três destinatários

Clara precisa do histórico comercial. A equipe técnica precisa de duração e classe de falha. A avaliação usa as mensagens fictícias rotuladas. Vamos guardar no histórico da empresa as quantidades sugeridas, a revisão de origem e os códigos escolhidos. O texto integral continua na ficha. O histórico resumido não permite recompor palavras apagadas. Ele também não prova que alguém leu uma sugestão só porque ela foi produzida.

**Arquivo `src/Resma.Web/Comercial/Historico.cs`**

```csharp
public static class Historico
{
    public static Evento Registrar(Sessao s, int id, int revisao, string acao) =>
        new(Guid.NewGuid(), s.Empresa, id, revisao, s.Pessoa.Id, DateTimeOffset.UtcNow, acao);

    public static async Task<IResult> Ler(int id, ResmaDb db, Sessao s)
    {
        if (!await db.Fichas.AnyAsync(f => f.Empresa == s.Empresa && f.Id == id))
            return Results.NotFound();
        var eventos = await db.Set<Evento>().Where(e => e.Empresa == s.Empresa && e.Ficha == id)
            .OrderBy(e => e.Revisao).ThenBy(e => e.Em)
            .Select(e => new { e.Id, e.Empresa, e.Ficha, e.Revisao, e.Autor, e.Em, e.Acao,
                nome = db.Users.Where(u => u.Empresa == s.Empresa && u.Id == e.Autor)
                    .Select(u => u.UserName).FirstOrDefault() })
            .ToArrayAsync();
        var recibo = await db.Set<Recibo>().SingleOrDefaultAsync(r => r.Empresa == s.Empresa && r.Ficha == id);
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
    public async Task<object> Ler(string texto, CancellationToken ct)
```

**Por**

```csharp
    public string Resumo { get; private set; } = "incompleta";
    public async Task<object> Ler(string texto, CancellationToken ct)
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

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            return Results.Ok(new { f.Revisao, resultado });
```

**Por**

```csharp
            db.Add(Historico.Registrar(s, id, f.Revisao, "Sugestão qwen3:0.6b / itens-v1 " + leitor.Resumo));
            await db.SaveChangesAsync(ct);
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
  painel.textContent = eventos.map(e =>
    "Revisão " + e.revisao + " · " + e.acao + " · " + (e.nome ?? "Usuário indisponível")).join("\n")
  if (recibo) painel.textContent += "\nComprovante " + recibo.id + " · " + reais(recibo.total)
}
```

**Em `tests/Resma.Tests/Fluxo.cs`, substitua**

```csharp
        Assert.Equal(14100, gravado.Total);
```

**Por**

```csharp
        Assert.Equal(14100, gravado.Total);
        Assert.Equal(1, await conferir.Set<Evento>().CountAsync(e => e.Acao == "Aprovação", ct));
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync(url + "/historico", ct)).StatusCode);
        var historia = await a.GetStringAsync(url + "/historico", ct);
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

**Encontre uma lacuna.** Se tirarmos o evento de edição, o comprovante ainda passa no teste de valor. Mas já não conseguimos defender a escolha de uma caixa. Em `./m sql` execute `SELECT "Revisao","Acao" FROM "Evento" WHERE "Ficha"=39 ORDER BY "Em";` e compare com o painel. Saia com `\q`. Descarte só os dados fictícios dos ensaios isolados. Qualquer política de retenção de uma operação real exigiria definir finalidade, acesso e prazo com os responsáveis.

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
        Assert.Contains("10 caixa", historico);
        Assert.Contains("P75-C", historico);
        Assert.DoesNotContain("dez resmas", historico);
        Assert.NotEqual(Guid.Empty, ultima);
    }
}
```

Rode `./m integrar`. A chamada controlada precisa criar um registro de sugestão, e a edição humana precisa aparecer em outro. A linha de teste que procura “10 caixa” falha se você registrar só a última edição. A conferência de `eco.Entradas` também denuncia uma chamada feita antes de verificar o papel de Nara. No teste de tela a seguir vamos controlar o tempo de chegada por outro caminho.

[Sumário](Sum%C3%A1rio.md) · [O atendimento inteiro pelo teclado](30%20-%20O%20atendimento%20inteiro%20pelo%20teclado.md)
