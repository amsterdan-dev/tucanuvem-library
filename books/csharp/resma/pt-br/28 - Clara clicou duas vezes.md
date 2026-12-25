# 28. Clara clicou duas vezes

Duas falhas parecem iguais para Clara. Na anterior o banco desfez o trabalho. Desta vez o banco confirmou e só a resposta se perdeu. Sem uma identidade para a intenção, um novo clique poderia autorizar outra operação.

## Uma chave criada antes de enviar

A operação é aprovar um documento em determinada ficha. O identificador do documento já aponta para um retrato imutável. A chave é única por pessoa e empresa nessa operação. Procure a chave depois da autorização e antes de rejeitar o estado fechado. Trocar a ordem dessas duas verificações transforma a recuperação legítima em conflito.

**Em `src/Resma.Web/Comercial/Aprovar.cs`, substitua**

```csharp
        if (f.Aprovada) return Results.Conflict();
```

**Por**

```csharp
        var anterior = await db.Set<Recibo>().SingleOrDefaultAsync(r =>
            r.Empresa == s.Empresa && r.Autor == autor && r.Chave == aceite.Chave);
        if (anterior != null)
            return anterior.Ficha == id && anterior.Documento == aceite.Documento
                ? Results.Ok(anterior) : Results.Conflict();
        if (f.Aprovada) return Results.Conflict();
```

A trava na pessoa coordena duas tentativas com a mesma chave até em fichas diferentes. A trava na ficha coordena pessoas diferentes. Mantenha os índices únicos como última defesa. O custo aqui é serializar aprovações de um mesmo vendedor. Mudar a ordem ou o escopo exige repetir a disputa.

**Em `src/Resma.Web/Pages/Mesa.cshtml`, substitua**

```cshtml
    <button id="regra">Consultar política de entrega</button>
```

**Por**

```cshtml
    <button id="regra">Consultar política de entrega</button>
    <button id="rever">Revisar proposta</button>
    <h2>Documento para aprovação</h2>
    <pre id="documento" role="status"></pre>
    <button id="aprovar" disabled>Aprovar internamente</button>
    <p id="confirmacao" role="status"></p>
```

**Em `src/Resma.Web/wwwroot/mesa.js`, substitua**

```javascript
let edicao = 0
```

**Por**

```javascript
let edicao = 0
const reais = n => (n / 100).toLocaleString("pt-BR", {style:"currency", currency:"BRL"})
const aprovar = document.querySelector("#aprovar")
const documento = document.querySelector("#documento")
const confirmacao = document.querySelector("#confirmacao")
const rever = document.querySelector("#rever")
let intencao
form.addEventListener("input", () => {
  if (!aprovar) return
  aprovar.disabled = true
  rever.disabled = true
  documento.textContent = "Edição alterada. Salve e revise novamente."
  intencao = null
})
rever?.addEventListener("click", async () => {
  if (edicao || rever.disabled) return
  rever.disabled = true
  aprovar.disabled = true
  intencao = null
  documento.textContent = "Carregando revisão…"
  confirmacao.textContent = ""
  try {
    const r = await api(raiz + "/revisoes?revisao=" + versao, "POST")
    if (!r.ok) throw new Error()
    const d = await r.json()
    if (edicao) return
    intencao = {documento: d.id, chave: d.chave}
    const c = d.foto.conta
    documento.textContent = ["Confira antes de aprovar · " + d.foto.comprador,
      ...c.parcelas.map(p => p.produto.nome + " · " + p.linha.quantidade +
        " × " + p.produto.unidade + " · " + reais(p.linha.total)),
      "Total · " + reais(c.total), d.diferenca == null ? "Primeira revisão" :
        "Variação · " + reais(d.diferenca), d.foto.prazo?.entrega ?? "Retirada"].join("\n")
    aprovar.disabled = false
  } catch {
    if (!edicao) documento.textContent = "Confira revisão, saldo, bairro e dúvidas."
  } finally { rever.disabled = Boolean(edicao) }
})
aprovar?.addEventListener("click", async () => {
  if (edicao || !intencao || aprovar.disabled) return
  rever.disabled = true
  aprovar.disabled = true
  try {
    const r = await api(raiz + "/aprovacoes", "POST", intencao)
    if (r.status >= 500) throw new Error()
    if (!r.ok) {
      confirmacao.textContent = "Aprovação recusada. Reabra a ficha e confira o estado salvo."
      intencao = null
      return
    }
    const d = await r.json()
    confirmacao.textContent = "Comprovante " + d.id + " · " + reais(d.total)
  } catch {
    confirmacao.textContent = edicao ? "Resultado incerto. Consulte a ficha salva." :
      "Resultado incerto. Repita com a mesma chave nesta aba."
    aprovar.disabled = Boolean(edicao)
  }
})
```

Faça a revisão de uma caixa e peça uma sugestão. As respostas usam regiões distintas. A proposta de uma caixa com o valor de R$ 300 deve continuar visível junto ao botão de aprovação mesmo que a sugestão indique dez. Edite a quantidade. O documento deve perder a validade. Se o envio ficar incerto, use o mesmo botão e a mesma intenção antes de editar. Se já editou, consulte a ficha em outra aba para reconciliar o estado.

Compare duas propostas de R$ 300. Uma compra dez resmas soltas. A outra compra uma caixa. Conferir só o total esconderia a diferença. Apresentamos o nome, a quantidade e a embalagem a partir do mesmo retrato que será aprovado. A chave fica em `intencao`, fora do texto da proposta.

O servidor gera a chave junto com o retrato. O navegador guarda o par antes do clique. A chave existe durante a vida da aba. Se perder a aba, aguarde a montagem da rota no capítulo 29 e então consulte o histórico antes de tentar outra intenção.

## Duas conexões disputam a mesma decisão

**Em `tests/Resma.Tests/Fluxo.cs`, substitua**

```csharp
        Assert.Equal(HttpStatusCode.Created, (await a.PostAsJsonAsync(aprovar, novo, ct)).StatusCode);
        Assert.Equal(14100, (await conferir.Set<Recibo>().SingleAsync(ct)).Total);
```

**Por**

```csharp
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
        Assert.Equal(gravado.Id, recuperado!.Id);
        Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync(aprovar,
            novo with { Documento = velho.Documento }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync(aprovar,
            novo with { Chave = Guid.NewGuid() }, ct)).StatusCode);
```

Rode `./m integrar`. Descartamos o corpo da resposta 201 para simular a perda do ponto de vista do consumidor. O teste não interrompe uma conexão física. Busque 200 e 201 sem presumir a ordem. Mova temporariamente o teste de ficha aprovada para antes da consulta da intenção. Na repetição aparecerá 409. Restaure e repita.

**A pessoa perdeu acesso.** O servidor deveria devolver o recibo antigo para alguém que já não pertence à empresa? Releia as duas primeiras consultas da transação. A autorização atual vem antes da recuperação. A chave permite reconhecer uma operação e não concede acesso por si só.

[Sumário](Sum%C3%A1rio.md) · [Quem escolheu dez caixas?](29%20-%20Quem%20escolheu%20dez%20caixas.md)
