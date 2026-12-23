# 13. Funciona no curl e falha na tela

O quiosque sul mostra a ficha 42. O norte exibe “Sem leitura”. Em ambos os casos o curl devolve o título correto. A pessoa de plantão sugere que o navegador esteja usando um endereço antigo. Que registro permitiria mostrar que o pedido chegou e que a falha aconteceu depois?

Há uma segunda reclamação. Desde que a equipe acrescentou um cabeçalho para identificar o balcão, o servidor não vê mais o GET do norte. Será a mesma investigação?

## A página e o recurso têm endereços próprios

O navegador transforma o HTML em uma árvore de nós, interpreta as regras de estilo e calcula como desenhar a página. Um script pode produzir uma segunda etapa de trabalho. No capítulo 1, o parágrafo existia antes de a API responder. O JavaScript localizou o nó e alterou seu conteúdo. Se houver uma folha de estilo ou imagem externa, cada dependência também terá seu próprio percurso. Um título visível prova muito pouco sobre as demais requisições. A [visão da navegação da MDN](https://developer.mozilla.org/en-US/docs/Web/Performance/Guides/How_browsers_work) ajuda a situar essas etapas.

A **origem** de uma URL HTTP é a combinação de esquema, host e porta efetiva. Para o endereço de referência `http://feira:8080/externa`, mude uma peça por vez.

| Documento | Mesma origem? | Razão |
| --- | --- | --- |
| `http://feira:8080/quiosque` | Sim | Só o caminho mudou |
| `http://feira:8081/quiosque` | Não | Porta diferente |
| `http://feira.test:8080/quiosque` | Não | Nome diferente, mesmo que resolva para o mesmo IP |
| `https://feira:8443/quiosque` | Não | Esquema e porta diferentes |

Em uma navegação HTTPS também haveria regras sobre carregar conteúdo HTTP inseguro. Para isolar a política de origem, usaremos apenas HTTP nas três portas. O próprio Kestrel as atende. A separação é percebida pelo navegador mesmo com um único processo.

A política de mesma origem restringe o que um programa de uma origem pode ler de outra. **CORS** é um mecanismo de compartilhamento entre origens. O navegador informa a origem solicitante com `Origin` e avalia a resposta. Para certos pedidos ele consulta antes se pode enviar a operação com aqueles método e campos. Essa consulta preliminar chama-se *preflight*.

## Prepare um quiosque permitido e outro fora da lista

No projeto da aula 12, acrescente duas entradas internas. Só a 8080 continua publicada na máquina pela porta configurada no Compose. O navegador do laboratório enxerga todas pela rede interna.

**Em `Feira/Program.cs`, substitua**

```csharp
    k.Listen(System.Net.IPAddress.Any, 8080);
```

**Por**

```csharp
    k.Listen(System.Net.IPAddress.Any, 8080);
    k.Listen(System.Net.IPAddress.Any, 8081);
    k.Listen(System.Net.IPAddress.Any, 8082);
```

Registre a política pelo nome. Permita à página do sul ler com GET e enviar o campo `X-Balcao`. Mantenha o norte de fora. O endereço da origem permitida não tem caminho nem barra final. A [documentação de CORS do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/cors?view=aspnetcore-10.0) explica essa correspondência e a ordem dos componentes.

**Arquivo `Feira/Origens.cs`**

```csharp
using System.Collections.Concurrent;

static class Origens
{
    public static void Preparar(IServiceCollection servicos) =>
        servicos.AddCors(o => o.AddPolicy("quiosque", regra => regra
            .WithOrigins("http://feira:8081")
            .WithMethods("GET")
            .WithHeaders("X-Balcao")));

    public static void Ativar(WebApplication app)
    {
        var trilhas = new ConcurrentDictionary<Guid, ConcurrentQueue<string>>();
        app.UseWhen(ctx => ctx.Request.Path.StartsWithSegments("/externa"), ramo =>
        {
            ramo.Use(async (ctx, proximo) =>
            {
                if (Guid.TryParse(ctx.Request.Query["caso"], out var id))
                    trilhas.GetOrAdd(id, _ => new()).Enqueue(ctx.Request.Method);
                await proximo(ctx);
            });
            ramo.UseCors("quiosque");
        });
        app.MapGet("/externa", () => Results.Ok(new { titulo = "A terceira margem" }));
        app.MapDelete("/trilhas/{id:guid}", (Guid id) =>
            trilhas.TryRemove(id, out var pedidos) ? pedidos.ToArray() : []);
        app.MapGet("/quiosque", () => Results.Content("""
            <!doctype html><html lang="pt-BR"><meta charset="utf-8">
            <title>Quiosque</title><h1>Feira</h1><p id="saida">Carregando</p>
            <script>
            const p = new URLSearchParams(location.search)
            const headers = p.has("balcao") ? {"X-Balcao": "sul"} : {}
            const url = "http://feira:8080/externa?caso=" + encodeURIComponent(p.get("caso"))
            fetch(url, { headers }).then(r => r.json())
                .then(f => document.querySelector("#saida").textContent = f.titulo)
                .catch(() => document.querySelector("#saida").textContent = "Sem leitura")
            </script></html>
            """, "text/html"));
    }
}
```

`UseWhen` limita a política ao recurso de leitura. O observador vem **antes** de `UseCors` para registrar até os pedidos preliminares que o middleware encerra. Um registro no próprio GET seria incapaz de demonstrar a diferença entre um OPTIONS negado e nenhum pedido. Cada cenário usa um identificador novo. DELETE coleta a trilha uma única vez.

O script da página lê os parâmetros, monta um destino conhecido e preenche `textContent` quando o JSON chega. O cabeçalho só aparece quando a visita pede a identificação do balcão. Tanto um bloqueio do navegador quanto uma falha de comunicação podem cair no mesmo `catch`. Por isso vamos inspecionar a trilha.

**Em `Feira/Program.cs`, substitua**

```csharp
var app = builder.Build();
app.UseResponseCaching();
```

**Por**

```csharp
Origens.Preparar(builder.Services);
var app = builder.Build();
Origens.Ativar(app);
app.UseResponseCaching();
```

A política deve rodar antes da reutilização de respostas pelo middleware de cache. Quando uma política varia por origem, confira também o que o intermediário coloca na chave de cache. Repassar indiscriminadamente qualquer origem recebida anularia a seleção que acabamos de fazer.

## Um cliente sem a política do navegador

Recrie os serviços. O curl permite enviar manualmente o campo e inspecionar o resultado. Ele não reproduz a decisão que o navegador toma para o código da página.

```bash
# Máquina A
./m up
./m curl -si -H 'Origin: http://feira:8082' http://feira:8080/externa
./m curl -si -H 'Origin: http://feira:8081' http://feira:8080/externa
```

As duas respostas são 200 com o mesmo JSON. Apenas a segunda traz `Access-Control-Allow-Origin: http://feira:8081`. Trocar manualmente `Origin` demonstrou por que esse campo não autentica o chamador. Proteja recursos privados com autenticação e autorização próprias. Avalie também proteção contra requisições forjadas quando o navegador envia credenciais automaticamente.

## Escute a pergunta que antecede o GET

Um GET entre origens sem campos adicionais neste exemplo pode ir direto. `X-Balcao` fica fora da lista de campos simples permitidos pela [regra de CORS](https://developer.mozilla.org/en-US/docs/Web/HTTP/Guides/CORS#preflighted_requests). O navegador consulta a política enviando OPTIONS ao endereço do recurso. Eis os campos relevantes de uma tentativa do sul, em recorte ilustrativo.

```text
Origin: http://feira:8081
Access-Control-Request-Method: GET
Access-Control-Request-Headers: x-balcao
```

O navegador confere a permissão para a origem, o método e o cabeçalho. Um status de sucesso no OPTIONS sozinho é insuficiente. Abra uma página nova por caso para evitar que uma autorização preliminar recente torne a observação ambígua. Também usaremos URLs distintas.

Além de conferir quais pedidos chegaram, verifique se quem está no quiosque consegue ver a mensagem.

**Arquivo `testes/cors.cjs`**

```js
const { chromium } = require("playwright")
const assert = require("node:assert/strict")

async function prova() {
    const navegador = await chromium.launch()
    try {
        for (const [porta, balcao, trilha, leu] of [
            [8082, false, ["GET"], false],
            [8082, true, ["OPTIONS"], false],
            [8081, true, ["OPTIONS", "GET"], true],
            [8080, true, ["GET"], true]
        ]) {
            const id = crypto.randomUUID()
            const aba = await navegador.newPage()
            const caminho = "/quiosque?caso=" + id + (balcao ? "&balcao" : "")
            await aba.goto("http://feira:" + porta + caminho)
            await aba.waitForFunction(() =>
                document.querySelector("#saida").textContent !== "Carregando",
                null, { timeout: 5000 })
            const saida = aba.locator("#saida")
            assert.equal(await saida.isVisible(), true, "o resultado do quiosque está oculto")
            const texto = await saida.innerText()
            const r = await fetch("http://feira:8080/trilhas/" + id,
                { method: "DELETE", signal: AbortSignal.timeout(3000) })
            const pedidos = await r.json()
            console.log(porta, pedidos.join("+"), texto)
            assert.deepEqual(pedidos, trilha)
            assert.equal(texto, leu ? "A terceira margem" : "Sem leitura")
            await aba.close()
        }
    } finally { await navegador.close() }
}
prova().catch(e => { console.error(e); process.exitCode = 1 })
```

```bash
# Máquina A
docker compose run --rm -T dev node testes/cors.cjs
echo "$?"
```

Compare a trilha do servidor e a frase na tela antes de consultar a explicação.

```text
8082 GET Sem leitura
8082 OPTIONS Sem leitura
8081 OPTIONS+GET A terceira margem
8080 GET A terceira margem
```

Na primeira visita o GET chegou. O JavaScript não conseguiu ler a resposta. Na segunda, sem a permissão preliminar, o navegador nem enviou o GET. A terceira preservou o campo e conseguiu ler os dados. A quarta é da mesma origem. Não precisou de negociação CORS. O código zero confirma o conjunto das quatro expectativas, inclusive os dois impedimentos intencionais.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato | proxy | cache | versoes | http3" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato | proxy | cache | versoes | http3 | cors" ;;
  cors) dev node testes/cors.cjs "$@" ;;
```

```bash
# Máquina A
./m cors
./m cache
```

Na cópia, confirme a sequência `./m up` e `./m cors` com a página intacta. Agora acrescente `hidden` ao elemento com `id="saida"` em `Feira/Origens.cs`. Salvar o arquivo deixa o processo antigo atendendo. Recrie a feira com `./m up` e repita `./m cors`. Mesmo com o texto no HTML, espere `o resultado do quiosque está oculto`. Retire o atributo e execute os dois comandos de novo para confirmar a recuperação.

## O que mudaria em produção?

1. Em uma cópia, substitua somente a origem permitida na política por `http://feira:8082`. Antes de recriar a API, preveja a primeira asserção que vai cair. Restaure o endereço original e confirme o resultado.
2. Um portal precisa exibir o calendário público de uma escola e também permitir alterar notas com sessão autenticada. Compare hospedar o painel e a API sob uma mesma origem com permitir o compartilhamento para o painel em outro domínio. Que riscos permanecem nas duas opções?

### Depois da tentativa

A primeira linha continua tendo GET, mas agora o norte consegue ler. A asserção sobre o texto falha. Um teste que só verifica a origem que deve funcionar deixaria uma ampliação acidental de permissões passar. Para integrar os dois quiosques legitimamente, autorize explicitamente ambos e acrescente uma terceira origem alheia à prova negativa.

Uma mesma origem simplifica o navegador e pode exigir coordenação na borda. Origens separadas permitem ciclos independentes e exigem um contrato explícito de compartilhamento. Para operação com credenciais, defina os destinos exatos e evite curingas. Nas duas opções, confira autorização do professor para a turma e proteção contra alterações indevidas. CORS não resolve essas decisões.

Agora já sabemos localizar o limite de uma falha. Falta responder a outra reclamação de Lia. Por que a segunda visita parece instantânea, mesmo quando os dados mudam?

[Voltar ao sumário](Sum%C3%A1rio.md)
