# 8. Posso enviar de novo?

Lia pede para ser avisada quando o exemplar chegar. O Wi-Fi cai no momento em que ela toca no botão. A tela oferece “tentar novamente”. A equipe descobre duas inscrições e quer simplesmente esconder o botão depois do primeiro toque.

Desenhe duas linhas do tempo. Em uma o pedido se perde antes de chegar. Na outra, só a resposta se perde. Em qual delas desabilitar o botão deixaria Lia sem inscrição? Em qual delas um segundo envio poderia duplicá-la?

## O significado da repetição

A [semântica dos métodos HTTP](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.2) distingue duas propriedades. Um método é **seguro** quando o cliente não solicita mudança de estado. Registrar uma leitura no log é compatível com GET. Cancelar uma inscrição por GET colocaria o usuário à mercê de uma prévia automática de links. A palavra “seguro” aqui não fala de criptografia.

Um método é **idempotente** quando o efeito pretendido de repetir pedidos idênticos equivale ao efeito de fazê-lo uma vez. Imagine uma inscrição com a chave K. Escrever “avisar = verdadeiro” duas vezes mantém verdadeiro. Escrever “inverta o aviso” duas vezes volta ao valor original. A segunda operação precisa de cuidado mesmo se as respostas forem sempre 204.

| Método | Decisão do cliente neste contrato | O que observar |
| --- | --- | --- |
| GET | Ler a lista ou um item | Contagem ou representação |
| HEAD | Consultar o item sem baixar o corpo | Status e campos disponíveis |
| OPTIONS | Descobrir operações anunciadas no item | Campo `Allow` |
| POST | Pedir que a coleção crie uma inscrição | Nova identidade e `Location` |
| PUT | Escrever a representação no endereço conhecido | Criação ou substituição |
| PATCH | Aplicar uma modificação à inscrição existente | Livro preservado e aviso atualizado |
| DELETE | Remover o vínculo com aquele endereço | Ausência após a operação |

Os três primeiros são seguros e idempotentes. PUT e DELETE são idempotentes e solicitam mudanças. HTTP não dá a mesma garantia geral a POST e PATCH. No nosso PATCH o documento significa “defina o aviso com este valor”. É um contrato particular em JSON. Outras APIs escolhem formatos de patch padronizados. A [RFC 5789](https://www.rfc-editor.org/rfc/rfc5789.html#section-2) explica por que o formato da alteração importa.

## Uma coleção pequena para tornar o efeito visível

Retome o capítulo 7. Cada execução vai criar um identificador de lista e uma chave de item. Para manter o foco no protocolo, o armazenamento vive em um processo e o único livro aceito é o 42. Essas listas não identificam pessoas nem disparam e-mail. Recriar o servidor descarta o estado.

**Arquivo `Feira/Interesses.cs`**

```csharp
using System.Collections.Concurrent;
using System.Text.Json.Serialization;

static class Interesses
{
    public static void Mapear(WebApplication app)
    {
        var listas = new ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, Escolha>>();
        var raiz = app.MapGroup("/listas/{lista:guid}");
        ConcurrentDictionary<Guid, Escolha> Itens(Guid lista) => listas.GetOrAdd(lista, _ => new());

        raiz.MapPost("/", (Guid lista, Escolha pedido) =>
        {
            if (pedido.Livro != 42) return Results.BadRequest();
            var chave = Guid.NewGuid();
            Itens(lista)[chave] = pedido;
            return Results.Created($"/listas/{lista}/{chave}", new { chave });
        });
        raiz.MapGet("/", (Guid lista) =>
            listas.TryGetValue(lista, out var itens) ? itens.Count : 0);
        const string item = "/{chave:guid}";
        raiz.MapMethods(item, ["GET", "HEAD"], (Guid lista, Guid chave) =>
            listas.TryGetValue(lista, out var itens) && itens.TryGetValue(chave, out var escolha)
                ? Results.Ok(escolha) : Results.NotFound());
        raiz.MapPut(item, (Guid lista, Guid chave, Escolha pedido) =>
        {
            if (pedido.Livro != 42) return Results.BadRequest();
            var itens = Itens(lista);
            if (itens.TryAdd(chave, pedido))
                return Results.Created($"/listas/{lista}/{chave}", pedido);
            itens[chave] = pedido;
            return Results.NoContent();
        });
        raiz.MapPatch(item, (Guid lista, Guid chave, Aviso ajuste) =>
        {
            if (!listas.TryGetValue(lista, out var itens) || !itens.TryGetValue(chave, out var antes))
                return Results.NotFound();
            return itens.TryUpdate(chave, antes with { Avisar = ajuste.Avisar }, antes)
                ? Results.NoContent() : Results.Conflict();
        });
        raiz.MapDelete(item, (Guid lista, Guid chave) =>
            listas.TryGetValue(lista, out var itens) && itens.TryRemove(chave, out _)
                ? Results.NoContent() : Results.NotFound());
        raiz.MapMethods(item, ["OPTIONS"], (HttpResponse resposta) =>
        {
            resposta.Headers.Allow = "GET, HEAD, PUT, PATCH, DELETE, OPTIONS";
            return Results.NoContent();
        });
    }
    public record Escolha(int Livro, [property: JsonRequired] bool Avisar);
    public record Aviso([property: JsonRequired] bool Avisar);
}
```

Leia primeiro o POST. A identidade nasce **dentro** do tratamento do pedido. Um reenvio entra de novo nesse código e recebe outro identificador. No PUT a chave já faz parte do caminho escolhido pelo cliente. A primeira gravação responde 201 e identifica o recurso em `Location`. A segunda substitui a representação e responde 204 sem corpo.

No PATCH, `with` fabrica uma cópia do registro com a mudança indicada. `TryUpdate` compara o estado observado com o atual antes de trocar. Se a comparação falhar, devolvemos conflito em vez de afirmar sucesso.

Lia ativou o aviso ontem. Hoje o aplicativo envia `{}` por engano. Ela pediu para desligar? Sem uma regra de presença, a leitura do JSON poderia preencher o `bool` com seu valor padrão, `false`. O servidor apagaria uma escolha sem receber a ordem.

`JsonRequired` exige a presença de `avisar`. Em um registro com parâmetros no construtor, `property:` põe a exigência na propriedade criada pelo C#. O tipo `bool` também recusa `null`. Um pedido incompleto recebe `400` antes de entrar na função. Para desligar, Lia envia `{"avisar":false}`. Exigimos a mesma clareza na criação e na substituição de uma inscrição.

O dicionário concorrente protege operações individuais em memória. `TryAdd` e uma atribuição posterior não são uma transação. A prova abaixo usa chamadas sequenciais e listas isoladas. Para lidar com edições concorrentes, seria preciso definir uma política, por exemplo comparar a versão lida pelo cliente com uma precondição `If-Match`. Para sobreviver a reinícios, também precisaríamos de persistência. A escolha do método HTTP não fornece nenhuma dessas garantias sozinha.

E se a mesma mensagem trouxer `{"avisar":true,"avisar":false}`? A presença do campo está garantida, mas os dois valores se contradizem. Vamos [recusar nomes repetidos](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0) na leitura do JSON das rotas mínimas. Configure o serviço antes de construir a aplicação. O pedido deve receber 400 e preservar a escolha de Lia.

**Em `Feira/Program.cs`, substitua**

```csharp
var app = builder.Build();
```

**Por**

```csharp
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.AllowDuplicateProperties = false);
var app = builder.Build();
```

**Em `Feira/Program.cs`, substitua**

```csharp
app.Run();
```

**Por**

```csharp
Interesses.Mapear(app);

app.Run();
```

## Verifique o estado, mesmo se o código parecer certo

Vamos usar o Node da bancada como cliente. `crypto.randomUUID()` separa cada ensaio. `fetch` aceita método, cabeçalhos e corpo. `JSON.stringify` produz o texto, enquanto `Content-Type` informa ao ASP.NET Core como interpretá-lo. A função `contar` faz uma consulta nova ao servidor. Se o PUT começar a criar uma chave aleatória por chamada, os dois códigos sozinhos podem passar e essa leitura vai acusar a duplicação.

O corpo de `Aviso` só define `avisar`. Nesta edição, o desserializador ignora um campo desconhecido como `livro` nesse PATCH. Ele não muda o livro da inscrição. Para conferir, acrescente `livro: 43` ao pedido de aviso e verifique se a leitura continua mostrando 42.

Dois pedidos iguais também passariam se o servidor ignorasse todas as substituições. Vamos ligar, repetir e desligar o aviso no mesmo endereço. Depois de cada PUT, um GET precisa mostrar o valor solicitado e a lista deve continuar com uma única inscrição. No PATCH, faça a leitura e a contagem dentro do laço. Se apenas a segunda tentativa funcionasse, uma leitura no fim esconderia a falha da primeira. Confira também se `Allow` enumera os seis métodos que a rota aceita. Para enviar a chave repetida no PATCH, passamos o JSON como texto. Um objeto JavaScript já teria perdido um dos valores antes do envio.

**Arquivo `testes/metodos.cjs`**

```js
const assert = require("node:assert/strict")
const base = "http://feira:8080/listas/" + crypto.randomUUID()
const item = "/" + crypto.randomUUID()
const dados = { livro: 42, avisar: false }

async function enviar(method, caminho, status, corpo) {
    const r = await fetch(base + caminho, {
        method, signal: AbortSignal.timeout(5000),
        headers: corpo ? { "Content-Type": "application/json" } : {},
        body: typeof corpo === "string" ? corpo : JSON.stringify(corpo)
    })
    assert.equal(r.status, status, method)
    return r
}
async function contar(total) {
    assert.equal(await (await enviar("GET", "", 200)).json(), total)
}
async function prova() {
    await contar(0)
    const a = await enviar("POST", "", 201, dados)
    const b = await enviar("POST", "", 201, dados)
    const chaves = []
    for (const r of [a, b]) {
        const { chave } = await r.json()
        assert.ok(chave)
        assert.equal(r.headers.get("location"), new URL(base).pathname + "/" + chave)
        assert.deepEqual(await (await enviar("GET", "/" + chave, 200)).json(), dados)
        chaves.push(chave)
    }
    assert.notEqual(chaves[0], chaves[1])
    await contar(2)
    console.log("Reenvio de POST gerou dois interesses")
    for (const chave of chaves)
        await enviar("DELETE", "/" + chave, 204)
    await contar(0)
    const criado = await enviar("PUT", item, 201, dados)
    await enviar("PUT", item, 204, dados)
    assert.equal(criado.headers.get("location"), new URL(base).pathname + item)
    await contar(1)
    assert.deepEqual(await (await enviar("GET", item, 200)).json(), dados)
    const ligado = { livro: 42, avisar: true }
    for (const estado of [ligado, ligado, dados]) {
        await enviar("PUT", item, 204, estado)
        assert.deepEqual(await (await enviar("GET", item, 200)).json(), estado,
            "PUT respondeu sem substituir o estado")
        await contar(1)
    }
    const opcoes = await enviar("OPTIONS", item, 204)
    const metodos = opcoes.headers.get("allow").split(",").map(m => m.trim()).sort()
    assert.deepEqual(metodos, ["DELETE", "GET", "HEAD", "OPTIONS", "PATCH", "PUT"])
    assert.equal(await (await enviar("HEAD", item, 200)).text(), "")
    for (let i = 0; i < 2; i++) {
        await enviar("PATCH", item, 204, { avisar: true })
        assert.deepEqual(await (await enviar("GET", item, 200)).json(), ligado)
        await contar(1)
    }
    for (const [metodo, caminho, pedido] of [
        ["PATCH", item, '{"avisar":true,"avisar":false}'],
        ["PATCH", item, {}], ["PATCH", item, { avisar: null }],
        ["PUT", item, { livro: 42 }], ["POST", "", { livro: 42 }]
    ]) {
        await enviar(metodo, caminho, 400, pedido)
        await contar(1)
        assert.deepEqual(await (await enviar("GET", item, 200)).json(), ligado)
    }
    await enviar("PATCH", item, 204, { avisar: false })
    assert.deepEqual(await (await enviar("GET", item, 200)).json(), dados)
    console.log("Omissão recusada, desligamento confirmado")
    await enviar("DELETE", item, 204)
    await enviar("GET", item, 404)
    await enviar("PATCH", item, 404, { avisar: true })
    await enviar("DELETE", item, 404)
    await contar(0)
    console.log("PUT 201/204, PATCH preservou livro, DELETE 204/404, saldo 0")
}
prova().catch(e => { console.error(e); process.exitCode = 1 })
```

```bash
# Máquina A
./m up
docker compose run --rm -T dev node testes/metodos.cjs
echo "$?"
```

A prova preserva a primeira resposta apenas para conferir e remover o que criou. O segundo POST não usa a informação dessa resposta. É assim que reproduzimos a decisão de repetir sem saber o resultado. Não houve queda real de Wi-Fi.

| Depois da ação | Tamanho observado | O que torna a próxima tentativa diferente |
| --- | --- | --- |
| Dois POSTs | 2 | As chaves geradas diferem |
| Excluir ambas | 0 | Voltamos ao mesmo ponto de partida |
| Criação e repetição do PUT | 1 | A chave existe no segundo pedido |
| Substituições por PUT | 1 | O GET confirma a mudança, a repetição e a volta ao valor inicial |
| Dois PATCHs com `true` | 1 | O segundo valor já era verdadeiro |
| Cinco pedidos inválidos | 1 | Cada `400` mantém o aviso ligado e a lista com um único item |
| PATCH com `false` | 1 | O livro continua na lista com o aviso desligado |
| DELETE, GET, PATCH e novo DELETE | 0 | O item ausente continua ausente, mesmo após o PATCH |

Procure `Reenvio de POST gerou dois interesses` e `DELETE 204/404, saldo 0`. O comando completo termina com zero. O 404 final é esperado. Se o teste cair antes da limpeza, recrie a feira. Isso apaga todas as listas fictícias desta instância.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos" ;;
  metodos) dev node testes/metodos.cjs "$@" ;;
```

```bash
# Máquina A
./m metodos
./m tela
```

## Uma regressão que cabe em uma linha

Na cópia de ensaio, dentro do PUT, substitua `itens.TryAdd(chave, pedido)` por `itens.TryAdd(Guid.NewGuid(), pedido)`. Recrie o servidor e execute `./m metodos`. O segundo PUT agora cria mais um recurso. Espere erro de asserção em PUT, com 201 em vez de 204, saída 1. A primeira divergência interrompe a prova. Restaure a chave do caminho, repita `./m up` e `./m metodos` e confirme o saldo final.

Experimente agora remover apenas `itens[chave] = pedido;`. A segunda chamada ainda responde 204. Qual GET denuncia o erro? Procure a mensagem `PUT respondeu sem substituir o estado` na primeira mudança de falso para verdadeiro. Restaure a atribuição, recrie a feira e repita o ensaio.

Para Lia, salve a identidade da tentativa antes de enviar o pedido e reutilize-a depois da falha. Uma chave nova por clique derruba a solução. Se só o servidor puder decidir a identidade, uma alternativa é associar ao POST uma chave de idempotência, o conteúdo do pedido e um recibo durável. Defina o prazo de retenção e a resposta para quem reutilizar a chave com outros dados.

## Sua vez de defender a escolha

1. Depois dos cinco pedidos inválidos, substitua somente o último PATCH por um PUT completo com `livro: 42` e `avisar: false`. Que dado muda? Use uma leitura do item antes de removê-lo.
2. Uma escola tem duas operações, “definir o limite de faltas para cinco” e “acrescentar uma falta”. Proponha dois contratos que suportem perda da resposta. Descreva o que continua arriscado se dois professores agirem ao mesmo tempo.

### Depois da tentativa

O PUT volta o aviso para falso. Uma representação antiga, ainda que idempotente, pode sobrescrever uma escolha mais recente. Definir o limite admite PUT com uma precondição de versão se houver concorrência. Para acrescentar uma falta, uma possibilidade é endereçar o registro pelo identificador da aula e do aluno. Outra é persistir o recibo da tentativa. Um contador incrementado cegamente não distingue duas aulas de um reenvio.

Quando o servidor confirmar a operação, ainda precisamos conferir **o que** ele entregou. Um cliente que esperava dados pode receber uma página HTML com status 200.

[Voltar ao sumário](Sum%C3%A1rio.md)
