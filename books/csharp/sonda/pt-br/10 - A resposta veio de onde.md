# 10. A resposta veio de onde?

Dois chamados chegam ao plantão. Ambos dizem “o livro sumiu, erro 404”. O primeiro contém um endereço antigo que a entrada da feira já não reconhece. O segundo usa o endereço correto para uma ficha que saiu do catálogo. Se a equipe do catálogo procurar as duas visitas em seus registros, quantas vai encontrar?

Na aula anterior seguimos um 302. Agora vamos inserir um intermediário que atende o cliente e faz outra chamada em seu nome. O cliente continua vendo o endereço da entrada.

## Duas conexões e duas decisões

Um **proxy reverso** recebe pedidos destinados ao serviço e escolhe como chegar à origem. Pode terminar TLS, servir uma resposta armazenada ou rejeitar uma rota sem procurar o servidor. Um proxy de saída, por outro lado, representa clientes ao acessar destinos. Neste laboratório a entrada só conhece uma origem.

```text
cliente → borda  ── se a rota for conhecida ──→ Kestrel
        ← status ← resposta recebida ou decisão da borda
```

A conexão TCP observada pelo Kestrel vem do intermediário. O IP da última conexão não é um identificador estável do visitante. Vamos gerar na borda um código aleatório por visita, enviá-lo à origem e devolvê-lo ao cliente. Assim podemos seguir o mesmo caso em registros independentes. Não confie em um identificador fornecido por terceiros para autorização.

## Um recibo mesmo quando a resposta se perde

Retome o capítulo 9. Registre a passagem **antes** de provocar o defeito. Usaremos um dicionário de curta duração. Uma consulta que consome o registro é uma mudança de estado, por isso escolhemos DELETE para retirar a evidência depois da prova. Uma aplicação de produção precisaria de registro durável, controle de acesso e retenção adequada. Aqui basta um processo com dados sintéticos.

**Arquivo `Feira/Passagens.cs`**

```csharp
using System.Collections.Concurrent;

static class Passagens
{
    public static void Mapear(WebApplication app)
    {
        var vistas = new ConcurrentDictionary<Guid, string>();
        app.MapDelete("/passagens/{id:guid}", (Guid id) =>
            vistas.TryRemove(id, out var modo) ? Results.Text(modo) : Results.NotFound());

        app.MapGet("/origem/{modo}", async (string modo, HttpContext ctx) =>
        {
            if (!Guid.TryParse(ctx.Request.Headers["X-Visita"], out var visita))
                return Results.BadRequest();

            vistas[visita] = modo;
            app.Logger.LogInformation("Origem {Visita} {Modo}", visita, modo);
            ctx.Response.Headers["X-Origem"] = visita.ToString();
            if (modo == "corte")
            {
                ctx.Abort();
                return Results.Empty;
            }
            if (modo == "espera")
                await Task.Delay(TimeSpan.FromSeconds(8), ctx.RequestAborted);
            if (modo == "ausente") return Results.NotFound();
            return Results.Ok(new { id = 42, titulo = "A terceira margem" });
        });
    }
}
```

Quando `ctx.Abort()` interrompe a troca, o código já registrou a visita. O cabeçalho preparado pode nunca sair do processo. No caso lento, `RequestAborted` permite encerrar a espera quando o cliente de origem abandona o pedido. Uma gravação já confirmada não seria desfeita por esse cancelamento. É a mesma janela de incerteza da lista de interesse.

**Em `Feira/Program.cs`, substitua**

```csharp
app.Run();
```

**Por**

```csharp
Passagens.Mapear(app);

app.Run();
```

## A borda precisa saber quando parar

Usaremos o [servidor HTTP do Node](https://nodejs.org/api/http.html) no contêiner do cliente. A porta zero evita reservas manuais. Esperar o evento `listening` garante que o endereço já existe. A função `abrir` também será útil para simular outros sites. O processo cria duas pontas de comunicação reais, ainda que o programa de teste e a borda compartilhem o mesmo contêiner.

**Arquivo `testes/borda.cjs`**

```js
const http = require("node:http")
const { once } = require("node:events")

async function abrir(atender) {
    const servidor = http.createServer((req, res) => {
        Promise.resolve().then(() => atender(req, res)).catch(() => {
            if (res.headersSent) res.destroy()
            else res.writeHead(500).end()
        })
    })
    servidor.listen(0, "127.0.0.1")
    await once(servidor, "listening")
    return {
        url: "http://127.0.0.1:" + servidor.address().port,
        fechar() { servidor.close(); servidor.closeAllConnections() }
    }
}

async function encaminhar(req, res) {
    const visita = crypto.randomUUID()
    res.setHeader("X-Visita", visita)
    const modo = req.url.slice(1)
    if (req.method !== "GET" || !["ok", "ausente", "corte", "espera"].includes(modo))
        return res.writeHead(404).end()

    const prazo = AbortSignal.timeout(2000)
    try {
        const r = await fetch("http://feira:8080/origem/" + modo, {
            headers: { "X-Visita": visita }, signal: prazo, redirect: "error"
        })
        const corpo = Buffer.from(await r.arrayBuffer())
        for (const nome of ["content-type", "x-origem"]) {
            const valor = r.headers.get(nome)
            if (valor) res.setHeader(nome, valor)
        }
        res.writeHead(r.status).end(corpo)
    } catch (e) {
        if (e.name === "TimeoutError" || e.name === "AbortError")
            res.writeHead(504).end()
        else if (e instanceof TypeError)
            res.writeHead(502).end()
        else throw e
    }
}
module.exports = { abrir, encaminhar }
```

Antes de buscar dados, limitamos caminho e método. A origem é fixa. Nunca transforme uma URL arbitrária recebida de um visitante em destino desse laboratório. Cada trecho da comunicação tem suas próprias regras de transporte. Por isso selecionamos dois campos da resposta em vez de copiar tudo. O Node cuida do tamanho e do encerramento da resposta que produz.

Esperamos todo o corpo pequeno antes de enviar os cabeçalhos. Isso deixa espaço para gerar um erro coerente quando a origem falha. Um vídeo grande exigiria transmissão progressiva e controle de memória. Se já tivéssemos enviado 200, não poderíamos trocá-lo por 502 no meio do corpo. O capítulo 7 mostrou o resultado que o cliente poderia observar.

Neste conjunto fechado, o rompimento da conexão se manifesta como `TypeError` no `fetch`. O sinal de dois segundos limita a espera da borda. A [semântica de gateway](https://www.rfc-editor.org/rfc/rfc9110.html#section-15.6.3) distingue uma resposta inválida da origem, 502, de uma resposta que não chegou a tempo, 504. Nem todo `TypeError` em JavaScript significa uma falha de transporte. Em um proxy de uso geral seria preciso classificar a causa e separar erros de programação.

## O teste conta passagens e compara identidades

Cada DELETE consome o registro na origem. Se a borda reutilizar um código, a consulta seguinte poderá encontrar uma visita aparentemente correta. Guarde os códigos num `Set` no cliente.

**Arquivo `testes/proxy.cjs`**

```js
const { abrir, encaminhar } = require("./borda.cjs")
const assert = require("node:assert/strict")

async function prova() {
    const vistos = new Set()
    const borda = await abrir(encaminhar)
    try {
        for (const [modo, status] of Object.entries({
            ok: 200, local: 404, ausente: 404, corte: 502, espera: 504, retorno: 200
        })) {
            const rota = modo === "retorno" ? "ok" : modo
            const r = await fetch(borda.url + "/" + rota, { signal: AbortSignal.timeout(6000) })
            const visita = r.headers.get("x-visita")
            assert.ok(visita)
            assert.equal(vistos.has(visita), false, "X-Visita repetido")
            vistos.add(visita)
            assert.equal(r.status, status)
            const prova = await fetch("http://feira:8080/passagens/" + visita,
                { method: "DELETE", signal: AbortSignal.timeout(3000) })
            assert.equal(prova.status, modo === "local" ? 404 : 200)
            if (prova.ok) assert.equal(await prova.text(), rota)
            const veio = r.headers.get("x-origem") === visita
            assert.equal(veio, status === 200 || modo === "ausente")
            if (r.ok) assert.equal((await r.json()).id, 42)
            console.log(modo, r.status, "chegou=" + prova.ok, "respondeu=" + veio, visita)
        }
    } finally { borda.fechar() }
}
prova().catch(e => { console.error(e); process.exitCode = 1 })
```

```bash
# Máquina A
./m up
docker compose run --rm -T dev node testes/proxy.cjs
echo "$?"
./m logs | grep 'Origem '
```

O primeiro programa entrega ao `grep`, pelo tubo `|`, as linhas de registro da feira. O filtro seleciona o marcador que adicionamos. Procure o identificador de cada chamada. A origem não imprime o identificador da rota `local`. Se a saída contiver ensaios anteriores, compare o código inteiro, nunca a posição da linha.

| Caso | HTTP | Registro na origem | Cabeçalho da origem recebido |
| --- | --- | --- | --- |
| `ok` | 200 | Sim | Sim |
| `local` | 404 | Não | Não |
| `ausente` | 404 | Sim | Sim |
| `corte` | 502 | Sim | Não |
| `espera` | 504 | Sim | Não |
| `retorno` | 200 | Sim | Sim |

O programa termina com zero. Ele dá seis segundos ao cliente para que a borda possa concluir seu próprio prazo de dois. A espera artificial seria de oito segundos. Se inverter os dois primeiros limites, o cliente pode desistir antes de conhecer a decisão da borda. Não há como deduzir 504 apenas da palavra “timeout” em uma tela.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato | proxy" ;;
  proxy) dev node testes/proxy.cjs "$@" ;;
```

```bash
# Máquina A
./m proxy
./m contrato
```

O último 200 é uma prova de recuperação com a rota saudável. A API não foi reiniciada. A borda de teste fecha as conexões no `finally`. Os modos de erro são caminhos deliberados de laboratório e não devem ser expostos em um serviço público.

## Desconfie da evidência incompleta

Na cópia de ensaio, suba a feira com `./m up` e confirme que `./m proxy` termina com zero. Troque `crypto.randomUUID()` em `testes/borda.cjs` pela string `"11111111-1111-4111-8111-111111111111"`. Repita `./m proxy` e procure `X-Visita repetido`. Restaure a geração por pedido e confira de novo. A borda é iniciada a cada prova.

1. Na cópia, retire `"x-origem"` da lista de campos repassados. Qual coluna da tabela muda sem que a API deixe de responder? Rode `./m proxy` e observe a primeira divergência. Restaure a lista e repita.
2. Um pagamento devolveu 504. O banco mostra um débito. Escreva uma orientação de atendimento que evite tanto cobrar novamente quanto prometer sucesso antes da confirmação.

### Depois da tentativa

A resposta saudável perde a marca da origem, mas o registro consumido continua presente. A asserção de identidade falha. Ausência de um cabeçalho isolado não prova que a origem ficou fora da conversa. Nos chamados de abertura, correlacione o identificador com o registro da origem e encaminhe o erro local à equipe da borda. Para o segundo chamado, verifique a existência da ficha.

No pagamento, consulte o estado durável com a identidade da operação e confronte o recibo do provedor. Enquanto houver dúvida, comunique que a confirmação está pendente. Uma repetição só cabe com a regra de deduplicação conhecida. O código 504 descreve a espera do intermediário. Não descreve o saldo do cliente.

Há outra situação em que procurar uma chamada na origem pode dar em nada. Uma cópia ainda válida pode ter respondido à visitante bem antes disso.

[Voltar ao sumário](Sum%C3%A1rio.md)
