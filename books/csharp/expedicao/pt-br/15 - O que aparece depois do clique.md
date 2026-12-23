# 15. O que aparece depois do clique

Pergunte a Bia quando ela considera uma caixa pronta. A resposta que orienta este exercício é simples. “Preciso ver o número e o peso. Se eu repetir o envio da mesma caixa, quero reconhecer o mesmo número. Se eu errar o peso na segunda vez, preciso de um aviso.”

Transforme a conversa em um critério de aceitação antes de abrir o editor. Dada uma remessa nova de 501 g, ao emitir duas vezes esperamos o mesmo número positivo na tela. Ao tentar de novo com 502 g, esperamos uma orientação sobre o peso. Uma mensagem genérica de sucesso seria um defeito mesmo com todos os contratos HTTP em ordem.

## Construa só o que a pessoa precisa usar

**Arquivo `src/Shipping/Counter.cs`**

```csharp
namespace Shipping;

public static class Counter
{
    public const string Html = """
        <!doctype html>
        <html lang="pt-BR">
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>Expedição</title>
        <h1>Emitir etiqueta</h1>
        <form>
          <label>Remessa <input name="shipment" required></label>
          <label>Gramas <input type="number" name="grams" min="1" max="30000" required></label>
          <button>Emitir</button>
        </form>
        <p role="status"></p>
        <script>
        const form = document.querySelector('form');
        const statusLine = document.querySelector('[role=status]');
        const controls = form.querySelectorAll('input, button');
        form.oninput = () => { statusLine.textContent = ''; };
        form.onsubmit = async event => {
          event.preventDefault();
          const parcel = { shipment: form.elements.shipment.value,
                           grams: form.elements.grams.valueAsNumber };
          controls.forEach(control => { control.disabled = true; });
          statusLine.textContent = 'Enviando';
          try {
            const response = await fetch('/etiquetas', {
              method: 'POST', headers: { 'Content-Type': 'application/json' },
              body: JSON.stringify(parcel)
            });
            if (response.status === 409) {
              statusLine.textContent = 'Confira o peso da remessa';
            } else if (response.status === 400) {
              statusLine.textContent = 'Confira os dados';
            } else {
              if (response.status !== 200) throw new Error();
              const data = await response.json();
              if (data.shipment !== parcel.shipment.toLowerCase() || data.grams !== parcel.grams ||
                  !Number.isInteger(data.number) || data.number <= 0) throw new Error();
              statusLine.textContent = 'Etiqueta #' + data.number + ' · ' + data.grams + ' g';
            }
          } catch {
            statusLine.textContent = 'Sem confirmação. Preserve a remessa.';
          } finally {
            controls.forEach(control => { control.disabled = false; });
          }
        };
        </script>
        </html>
        """;
}
```

Um HTTP 200 sozinho não identifica a etiqueta da caixa. Compare a remessa e o peso com os valores enviados. O servidor escreve o UUID em minúsculas, por isso normalizamos as letras da entrada para comparar. O número da etiqueta deve ser inteiro e positivo. Diante de qualquer divergência, guarde a remessa para conferir a emissão.

A chave vem da caixa. Imagine que Ana envia uma remessa de 501 g. Enquanto o serviço responde, ela já digita o código da próxima caixa. Quando o número aparece, a qual pacote ela deve colar a etiqueta? Desabilitar só o botão não resolve. Desabilitamos também os dois campos durante o envio e liberamos os três controles no `finally`. Uma edição depois da resposta limpa a mensagem antiga. Em caso de incerteza mantemos os dados no formulário. `textContent` trata a mensagem como texto. A região de status dá um destino estável ao anúncio da resposta.

**Em `src/Shipping/Program.cs`, substitua**

```csharp
if (builder.Configuration["Partner"] is { } partner)
    app.MapPartner(new Uri(partner));
app.MapQuoteRoutes();
app.MapGet("/pronto", () => Results.Ok(new { service = "expedicao" }));
```

**Por**

```csharp
if (builder.Configuration["Partner"] is { } partner)
    app.MapPartner(new Uri(partner));
app.MapGet("/balcao", () => Results.Content(Counter.Html, "text/html"));
app.MapQuoteRoutes();
app.MapGet("/pronto", () => Results.Ok(new { service = "expedicao" }));
```

Já podemos experimentar com `./m run` e a página [do balcão local](http://127.0.0.1:5097/balcao) na porta padrão. Use `11111111-1111-4111-8111-111111111111` como remessa. Para a prova automática você pode deixar a bancada desligada. O navegador também rodará em Docker.

## Veja passar o pedido antes de cobrar a resposta

**Arquivo `labs/Browser/journey.mjs`**

```js
import { chromium } from 'playwright-core'
import { randomUUID } from 'node:crypto'
import assert from 'node:assert/strict'

const browser = await chromium.launch({ executablePath: '/usr/bin/chromium' })
try {
  const page = await browser.newPage({ viewport: { width: 360, height: 740 } })
  page.setDefaultTimeout(7000)
  await page.goto('http://api:8080/balcao')
  const shipment = randomUUID()
  await page.getByLabel('Remessa').fill(shipment)
  async function send(grams, code) {
    await page.getByLabel('Gramas').fill(String(grams))
    const pending = page.waitForResponse(r =>
      r.request().method() === 'POST' && r.url().endsWith('/etiquetas'))
    await page.getByRole('button', { name: 'Emitir' }).click()
    const response = await pending
    assert.equal(response.status(), code)
    assert.deepEqual(response.request().postDataJSON(), { shipment, grams })
    const body = await response.json()
    if (code === 200) {
      assert.equal(body.shipment, shipment)
      assert.equal(body.grams, grams)
    } else {
      assert.equal(body.status, 409)
    }
    const expected = code === 409 ? 'Confira o peso da remessa'
      : 'Etiqueta #' + body.number + ' · ' + grams + ' g'
    await page.getByRole('status').getByText(expected, { exact: true }).waitFor()
    return body.number
  }
  const first = await send(501, 200)
  assert.ok(Number.isInteger(first) && first > 0)
  assert.equal(await send(501, 200), first)
  await send(502, 409)
  assert.equal(await send(501, 200), first)
  console.log('OK — emissão, repetição e conflito no navegador')

  const grams = page.getByLabel('Gramas')
  const parcel = page.getByLabel('Remessa')
  const button = page.getByRole('button', { name: 'Emitir' })
  const status = page.getByRole('status')
  const next = randomUUID()
  await parcel.fill(next)
  assert.equal(await status.textContent(), '')
  await grams.fill('760')
  const release = Promise.withResolvers()
  await page.route('**/etiquetas', async route => {
    await release.promise
    await route.abort()
  }, { times: 1 })
  const sending = page.waitForRequest('**/etiquetas')
  await button.click()
  assert.deepEqual((await sending).postDataJSON(), { shipment: next, grams: 760 })
  try {
    assert.equal(await status.textContent(), 'Enviando')
    for (const input of [parcel, grams, button]) assert.ok(await input.isDisabled())
    await page.keyboard.type('9')
    assert.equal(await grams.inputValue(), '760')
  } finally {
    release.resolve()
  }
  await status.getByText('Sem confirmação. Preserve a remessa.', { exact: true }).waitFor()
  for (const input of [parcel, grams, button]) assert.ok(await input.isEnabled())
  assert.equal(await parcel.inputValue(), next)
  assert.equal(await grams.inputValue(), '760')
  for (const wrong of [
    { shipment, grams: 760, number: 8 },
    { shipment: next, grams: 806, number: 8 },
    { shipment: next, grams: 760, number: 0 },
    { shipment: next, grams: 760, number: 1.5 }
  ]) {
    await page.route('**/etiquetas', route => route.fulfill({ json: wrong }), { times: 1 })
    const pending = page.waitForResponse('**/etiquetas')
    await button.click()
    assert.equal((await pending).status(), 200)
    await status.getByText('Sem confirmação. Preserve a remessa.', { exact: true }).waitFor()
    assert.equal(await parcel.inputValue(), next)
    assert.equal(await grams.inputValue(), '760')
  }
  console.log('OK — quatro recibos incoerentes recusados')
  await parcel.fill(next.toUpperCase())
  const retry = page.waitForResponse('**/etiquetas')
  await button.click()
  const result = await retry
  assert.equal(result.status(), 200)
  const label = await result.json()
  assert.equal(label.shipment, next)
  assert.equal(label.grams, 760)
  assert.ok(Number.isInteger(label.number) && label.number > 0)
  await status.getByText('Etiqueta #' + label.number + ' · 760 g', { exact: true }).waitFor()
  console.log('OK — campos protegidos durante o envio e recuperados após a falha')
} finally {
  await browser.close()
}
```

O teste encontra os controles por rótulo ou função. Ele começa a ouvir a rede **antes** do clique. Se assinasse o evento depois, uma resposta rápida poderia escapar. Esperar só pelo texto da segunda emissão seria ainda mais perigoso. A primeira mensagem já contém exatamente o que queremos ler na segunda.

A página envia cinco pedidos de fato ao servidor. Além deles, o navegador intercepta uma tentativa para simular a perda da conexão e outras quatro para devolver respostas com outra remessa, peso incorreto, número zero ou número fracionário. Cada uma deve manter o aviso de falta de confirmação. No último envio real, digitamos o mesmo UUID em maiúsculas.

Entre os envios reais, a quarta chamada volta aos 501 g depois da recusa de 502 g. A tela ainda mostrava o aviso. Para passar, precisa sair desse estado, exibir o número original e recuperar o peso correto. Se o botão permanecer bloqueado após o conflito, o quarto clique também denunciará o problema. A resposta HTTP permite conferir a remessa mesmo que a tela só mostre peso e número.

**Como observar o meio da operação?** Uma rede rápida pode concluir o pedido antes da inspeção. A [interceptação do Playwright](https://playwright.dev/docs/network#abort-requests) segura apenas o próximo envio. `release.promise` é a espera e `release.resolve()` dá o sinal de liberação. Enquanto a requisição está parada, exigimos os dois campos e o botão desabilitados. Ao liberar, simulamos uma interrupção da rede. O aviso de falha deve surgir sem apagar os dados. A repetição usa o serviço verdadeiro do laboratório, com a remessa e o peso que ficaram no formulário.

O envio interrompido foi bloqueado no navegador antes de sair para a rede. Ele testa a reação do formulário, sem reproduzir o caso em que o servidor gravou e a resposta se perdeu. Esse segundo caminho ficou a cargo do capítulo 11.

A janela tem 360 pixels de largura. Conferimos o pedido efetivo e o texto depois da resposta. A identidade nasce no teste e passa pelo formulário. O número nasce no servidor e deve voltar ao mesmo operador. Um clique que não envia nada, um peso convertido para texto e uma mensagem errada produzem sintomas diferentes.

**Arquivo `labs/Browser/Dockerfile`**

```dockerfile
FROM node:26-alpine
WORKDIR /lab
RUN apk add --no-cache chromium && npm install --no-audit --no-fund playwright-core@1.66.0
COPY journey.mjs .
USER node
CMD ["node", "journey.mjs"]
```

Usamos [Playwright em Docker](https://playwright.dev/docs/docker) com o Chromium da distribuição para esta página local conhecida. A instalação pode demorar na primeira execução. A versão do navegador acompanha a distribuição. Se a equipe precisar reproduzir exatamente uma versão, fixe a imagem validada e mantenha a combinação com a biblioteca sob teste.

**Arquivo `compose.browser.yaml`**

```yaml
services:
  browser:
    build: ./labs/Browser
```

Reaproveite a prova do capítulo 7. O segundo arquivo Compose acrescenta o navegador à mesma rede. O endereço de destino é o serviço `api`. Dentro do navegador, `localhost` apontaria para o próprio container do Chromium.

```bash
# Máquina
(
  set -eu
  trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="exp-ui-${trial_id:?}"
  echo "Ensaio $project" >&2
  dc() { docker compose -p "$project" -f compose.prova.yaml -f compose.browser.yaml "$@"; }
  trap 'dc down --volumes --rmi local' EXIT
  dc up -d --build api
  dc run --rm --build -T client
  dc run --rm --build -T browser
)
```

**Arquivo `scripts/browser.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
project="exp-browser-${trial_id:?}"
echo "Ensaio $project" >&2
dc() { docker compose -p "$project" -f compose.prova.yaml -f compose.browser.yaml "$@"; }
trap 'dc down --volumes --rmi local' EXIT
dc up -d --build api
dc run --rm --build -T client
dc run --rm --build -T browser
```

Ao acrescentar `browser`, execute o arquivo com Bash na máquina. A rotina repete o ensaio anterior em outro projeto descartável.

**Em `m`, substitua**

```bash
    db) fixed "$@"; bash scripts/db.sh ;;
    help|-h|--help)
```

**Por**

```bash
    db) fixed "$@"; bash scripts/db.sh ;;
    browser) fixed "$@"; bash scripts/browser.sh ;;
    help|-h|--help)
```

**Em `m`, substitua**

```bash
  db                  Ensaiar persistência e concorrência
HELP
```

**Por**

```bash
  db                  Ensaiar persistência e concorrência
  browser             Percorrer o balcão no Chromium
HELP
```

```bash
# Máquina
./m browser
```

Retire temporariamente `input, ` do seletor de `controls`. Rode `./m browser` de novo. A prova das quatro primeiras respostas ainda pode passar. A de edição durante a espera deve falhar. Restaure o seletor e repita o comando antes de continuar.

## Exercício · Separe a tela do restante

Em uma cópia, altere somente a mensagem de conflito da página para `Etiqueta emitida`. Qual prova pode continuar verde?

**Resposta comentada.** O cliente HTTP ainda vê `409` e o navegador recebe o mesmo status. A espera pelo texto correto vence sem encontrar a orientação. Se o cliente de rede já parasse antes do Chromium, comece pela imagem e pela API. Para dúvidas sobre persistência ou o parceiro lento, use `./m db`. Esta jornada vai da interface até o depósito em memória da imagem. Ela não atravessa o parceiro, o banco nem uma impressora física.

**A seguir** · [A linha executada e o erro invisível](16%20-%20A%20linha%20executada%20e%20o%20erro%20invis%C3%ADvel.md)
