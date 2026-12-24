# 30. O atendimento inteiro pelo teclado

Cubra o mouse. Um leitor de tela anuncia que a análise acabou? A atualização empurra o foco para outro campo? Se o orçamento some quando a conexão falha, todos os nossos testes de soma continuam verdes. Vamos levar essas perguntas até um navegador de verdade.

## A revisão tem de caber na tela

Separe a edição da proposta e mantenha os rótulos junto das entradas. A revisão deve mostrar valores em reais, o produto e o aumento. O texto sugerido precisa preservar a origem. Na tela estreita, uma palavra longa não deve fazer o usuário rolar toda a página de lado.

**Arquivo `src/Resma.Web/wwwroot/mesa.css`**

```css
* { box-sizing: border-box }
body { margin: 0; background: #f5f4ee; color: #172f32; font: 1rem/1.55 system-ui }
main { max-width: 52rem; margin: auto; padding: clamp(.85rem,4vw,2.4rem) }
h1, h2 { font-family: Georgia,serif; line-height: 1.2 }
h1 { border-top: .5rem solid #26665b; padding-top: 1rem }
fieldset { min-width: 0; margin: 1rem 0; border: 0; background: white; padding: 1rem }
fieldset div { display: grid; grid-template-columns: 1fr 1fr; gap: .7rem }
label { display: block; font-weight: 600; min-width: 0 }
input, textarea, button { font: inherit; margin: .25rem 0 .8rem; padding: .6rem; border-radius: .25rem }
input, textarea { max-width: 100%; border: 1px solid #647777 }
input:not([type=checkbox]), textarea { display: block; width: 100% }
textarea { min-height: 8rem }
button { background: #175547; color: white; cursor: pointer; border: 0 }
button:disabled { background: #58676a; cursor: default }
:focus-visible { outline: 3px solid #b54b15; outline-offset: 2px }
pre { white-space: pre-wrap; overflow-wrap: anywhere; font: inherit }
pre:not(:empty) { background: #fff1c6; padding: 1rem; border-left: .3rem solid #95610b }
@media (max-width: 27rem) { fieldset div { display: block } }
```

**Em `src/Resma.Web/Pages/Mesa.cshtml`, substitua**

```cshtml
<title>Resma · Mesa</title>
```

**Por**

```cshtml
<title>Resma · Mesa</title>
<link rel="stylesheet" href="/mesa.css">
```

**Em `src/Resma.Web/Pages/Entrar.cshtml`, substitua**

```cshtml
<title>Resma · Entrar</title>
```

**Por**

```cshtml
<title>Resma · Entrar</title>
<link rel="stylesheet" href="/mesa.css">
```

**Em `src/Resma.Web/wwwroot/mesa.js`, substitua**

```javascript
    painel.textContent = "Confira antes de aprovar\n" + JSON.stringify(d, null, 2)
```

**Por**

```javascript
    const reais = n => (n/100).toLocaleString("pt-BR",{style:"currency",currency:"BRL"})
    const c = d.foto.conta
    painel.textContent = ["Confira antes de aprovar · " + d.foto.comprador,
      ...c.parcelas.map(p => p.produto.codigo + " · " + p.linha.quantidade +
        " × " + p.produto.unidade + " · " + reais(p.linha.total)),
      "Total " + reais(c.total), d.diferenca == null ? "Primeira revisão" :
        "Variação " + reais(d.diferenca), d.foto.prazo?.entrega ?? "Retirada"].join("\n")
```

## Um banco só para o navegador

O atalho de preparação abaixo só existe no ambiente de desenvolvimento e recusa qualquer outro nome de banco. No Compose de testes, reutilize o serviço `testes` como base, sem iniciar o executor de integração ao mesmo tempo. O navegador acessa a aplicação pela rede privada.

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
app.UseStaticFiles();
```

**Por**

```csharp
if (args.Contains("ensaiar"))
{
    using var escopo = app.Services.CreateScope();
    var db = escopo.ServiceProvider.GetRequiredService<ResmaDb>();
    if (!app.Environment.IsDevelopment() || db.Database.GetDbConnection().Database != "provas")
        throw new InvalidOperationException("Use o banco descartável.");
    await db.Database.MigrateAsync();
    await Sessao.Preparar(app.Services, true);
}
app.UseStaticFiles();
```

**Em `compose.test.yaml`, substitua**

```yaml
    command: dotnet run --project tests/Resma.Tests
```

**Por**

```yaml
    command: dotnet run --project tests/Resma.Tests
  aplicacao:
    extends: {service: testes}
    command: dotnet run --project src/Resma.Web -- ensaiar
    healthcheck:
      test: ["CMD", "curl", "-fsS", "http://localhost:8080/turno"]
      interval: 3s
      retries: 100
  browser:
    image: mcr.microsoft.com/playwright:v1.66.1-noble
    depends_on:
      aplicacao: {condition: service_healthy}
    working_dir: /tmp/prova
    volumes: ["./tests/Resma.Browser:/casos:ro"]
    command: ["bash","-ec","npm install --no-audit --no-fund --ignore-scripts playwright@1.66.1 && cp /casos/turno.mjs . && node turno.mjs"]
```

O dublê do navegador intercepta apenas a sugestão. Ele testa a reação da página e **não grava um evento no servidor**. Os demais envios atravessam cookies, formulário e banco. A chave vem do servidor, inclusive na rede HTTP interna do teste. A implantação usará HTTPS.

**Arquivo `tests/Resma.Browser/turno.mjs`**

```javascript
import {chromium} from "playwright"
import assert from "node:assert/strict"
const origem = "http://aplicacao:8080"
const navegador = await chromium.launch()
async function entrar(nome) {
  const p = await navegador.newPage({viewport:{width:320,height:760}})
  p.setDefaultTimeout(10000)
  await p.goto(origem + "/entrar")
  await p.getByLabel("Nome").fill(nome)
  await p.getByLabel("Nome").press("Enter")
  await p.waitForURL("**/mesa")
  return p
}
try {
  const p = await entrar("Clara")
  const botao = nome => p.getByRole("button",{name:nome, exact:true})
  const texto = p.getByLabel("Conversa")
  const campo = nome => p.getByLabel(nome,{exact:true})
  const salvar = async () => {
    const volta = p.waitForNavigation()
    await botao("Salvar").press("Enter")
    await volta
    await texto.waitFor()
  }
  await texto.fill("Me vê 2 de A4 75g.")
  await salvar()
  await botao("Revisar proposta").press("Enter")
  await p.getByRole("status").filter({hasText:"Confira revisão"}).waitFor()
  await texto.fill("Na semana passada foram 9 caixas. Hoje quero 3 resmas de A4 75g.")
  await campo("Código 1").fill("P75-R")
  await campo("Quantidade 1").fill("3")
  await salvar()
  await p.getByText("Prévia · 90 reais").waitFor()
  await texto.fill("Uma caixa com dez resmas de A4")
  await salvar()
  let liberar
  const espera = new Promise(resolve => { liberar = resolve })
  await p.route("**/sugestoes", async route => {
    await espera
    await route.fulfill({json:{revisao:3, resultado:{quantidade:10,unidade:"caixa"}}})
  })
  const chamada = p.waitForRequest("**/sugestoes")
  await botao("Sugerir sobre a ficha salva").press("Enter")
  await chamada
  await campo("Quantidade 1").fill("1")
  const volta = p.waitForResponse("**/sugestoes")
  liberar()
  await volta
  assert.equal(await campo("Quantidade 1").inputValue(),"1")
  assert.equal(await campo("Quantidade 1").evaluate(e => e === document.activeElement),true)
  await p.getByRole("status").filter({hasText:"Salve"}).waitFor()
  await campo("Código 1").fill("P75-C")
  await texto.fill("Uma caixa com dez resmas de A4\n75 g, Centro")
  await campo("Bairro").fill("Centro")
  await p.getByRole("checkbox").press("Space")
  await salvar()
  assert.equal(await p.getByRole("checkbox").isChecked(),true)
  await botao("Revisar proposta").press("Enter")
  await p.getByRole("status").filter({hasText:"300,00"}).waitFor()
  await botao("Aprovar internamente").press("Enter")
  await p.getByRole("status").filter({hasText:"Comprovante"}).waitFor()
  await botao("Histórico da ficha").press("Enter")
  await p.getByRole("status").filter({hasText:"Aprovação"}).waitFor()
  assert.ok(await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth))
  await p.reload()
  await p.getByText("Aprovado · 300 reais").waitFor()
  assert.equal(await botao("Salvar").isDisabled(),true)
  const b = await entrar("Bia")
  assert.equal(await b.getByLabel("Conversa").inputValue(),"")
  console.log("Mesa 320 · teclado · atraso · recibo · isolamento")
} finally { await navegador.close() }
```

Na máquina, crie outro `TESTE="resma-teste-$RANDOM-$RANDOM"` e exporte `DONO` como no capítulo 15. Use `docker compose -p "$TESTE" -f compose.test.yaml run --rm -T browser`. Confira o nome e desmonte só essa prova com `docker compose -p "$TESTE" -f compose.test.yaml down -v`.

**Em `m`, substitua**

```bash
  integrar)
```

**Por**

```bash
  navegador)
    TESTE="resma-teste-$RANDOM-$RANDOM"
    prova() { dc -p "$TESTE" -f compose.test.yaml "$@"; }
    echo "Banco descartável $TESTE"
    trap 'prova down -v' EXIT
    prova run --rm -T browser ;;
  integrar)
```

Rode `./m navegador`. Se a espera expirar, leia a primeira ação que não encontrou destino. Antes de aumentar o tempo, verifique a mensagem da página e se a aplicação está saudável. Retire temporariamente o teste de edição no retorno da sugestão. O painel passa a exibir a proposta antiga. Restaure.

**Faça também a passagem humana.** Use Tab para seguir todo o caminho, sem saltar direto para o controle como o robô faz. Verifique o contorno, o anúncio de mudanças no leitor de tela e se a ordem é confortável. Um seletor por papel não prova como uma pessoa ouve a página. A próxima falha é mais demorada, uma chamada que não termina.

[Sumário](Sum%C3%A1rio.md) · [O atendimento não pode esperar para sempre](31%20-%20O%20atendimento%20n%C3%A3o%20pode%20esperar%20para%20sempre.md)
