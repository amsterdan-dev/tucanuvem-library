# 9. Um erro com status 200

Lia consegue abrir o atalho antigo da feira no navegador. O painel da gráfica, que usa o mesmo atalho, parou de imprimir. O desenvolvedor informa que recebeu 200 e que o primeiro caractere do suposto JSON é `<`. Antes de olhar os registros, faça duas apostas. Que recurso respondeu primeiro? Quem decidiu ir ao segundo endereço?

## Três decisões diferentes

Volte ao capítulo 1. A página HTML e os dados que a preenchem são recursos diferentes. A **representação** é a forma como o servidor comunica o estado de um recurso naquela resposta. O mesmo livro pode aparecer em HTML para uma pessoa ou em JSON para um programa. Acertar o caminho é necessário, mas a conversa ainda depende do tipo de dados.

| Pergunta | Onde olhar | Exemplo |
| --- | --- | --- |
| Que formatos de resposta o cliente aceita? | `Accept` na requisição | `application/json` |
| Que formato este corpo realmente declara? | `Content-Type` na mensagem que traz o corpo | `text/html; charset=utf-8` |
| Para onde o cliente pode seguir? | `Location` no redirecionamento | `/livros/42` |

Leia `Accept: application/json, text/plain;q=0.5` como uma preferência por JSON, com texto simples de menor peso. `q=0` exclui o tipo correspondente. A preferência não garante a escolha. A [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110.html#section-12.5.1) permite que um servidor desconsidere a preferência quando não encontra uma representação aceitável. Vamos testar quando a gráfica recebe uma recusa explícita e quando ainda precisa conferir o formato por conta própria.

## Uma segunda entrada para o mesmo catálogo

Mantenha as rotas anteriores. Para estudar seleção de formato, acrescente um controlador MVC. Ele usa os formatadores do ASP.NET Core para escrever objetos. A rota `/api/livros/42` continua como controle. Não extrapole para todas as Minimal APIs uma política ativada nos controladores.

### Por que manter os dois caminhos?

A Microsoft [recomenda começar APIs novas com Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/apis?view=aspnetcore-10.0). A primeira rota atende ao navegador de Lia e tem um formato combinado. O `Results.Ok` usado ali escreve o objeto como JSON. Se o cliente mandar `Accept: application/xml`, esse código continuará entregando JSON. O consumidor ainda precisa ler o tipo recebido.

A gráfica quer uma recusa quando nenhum dos formatos oferecidos servir. Poderíamos examinar `Accept` manualmente em cada rota, mas seria preciso interpretar listas, preferências e alternativas. Aqui o custo de registrar MVC compra uma [seleção de formatadores compartilhada](https://learn.microsoft.com/en-us/aspnet/core/web-api/advanced/formatting?view=aspnetcore-10.0). O `Ok` de `ControllerBase` passa o objeto a esse mecanismo. Usar o mesmo nome de método em outro tipo não garante a mesma negociação. Se a gráfica passasse a exigir sempre JSON e dispensasse a recusa por formato, valeria reconsiderar a segunda rota.

**Arquivo `Feira/FichasController.cs`**

```csharp
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("fichas")]
public class FichasController : ControllerBase
{
    [HttpGet("{id:int}")]
    public IActionResult Consultar(int id)
    {
        Response.Headers.Vary = "Accept";
        if (id != 42)
            return Problem(statusCode: 404, title: "Ficha ausente",
                type: "https://feira.test/problemas/ficha-ausente");
        return Ok(new { id, titulo = "A terceira margem" });
    }

    [HttpPost("conferir")]
    [Consumes("application/json")]
    public IActionResult Conferir(Consulta entrada) => Consultar(entrada.Id);

    public record Consulta(int Id);
}
```

`[ApiController]` habilita convenções de API. `[Route]` define o prefixo. `[Consumes]` restringe a representação recebida pelo POST. Para evitar confundir erro de formato com publicação, o POST de conferência apenas consulta o livro cujo identificador veio no corpo.

Ao devolver um objeto, `Ok` permite que o formatador escolha a representação. `Vary: Accept` avisa a um cache que esse campo pode distinguir respostas para o mesmo caminho. Em um erro, `Problem` entrega um documento com significado estruturado. O identificador `type` representa uma categoria estável, enquanto o título é texto para pessoas. A [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457.html) recomenda considerar o status efetivo da mensagem. Nunca use a frase traduzida do título como chave de uma regra.

Há uma decisão separada no sentido de entrada. O que significa receber `{}`? Se usássemos o valor padrão zero, a busca devolveria 404 por um número que ninguém escolheu. E se chegarem dois números no campo `id`? Nas opções do formatador JSON de MVC, exija o argumento do construtor e [recuse propriedades repetidas no .NET 10](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0). A convenção de [resposta automática de `ApiController`](https://learn.microsoft.com/en-us/aspnet/core/web-api/?view=aspnetcore-10.0#automatic-http-400-responses) encerra esses pedidos com 400 antes da consulta. Essa configuração afeta os controladores. As rotas mínimas usam as opções de JSON que configuramos no capítulo 8.

**Em `Feira/Program.cs`, substitua**

```csharp
var app = builder.Build();
```

**Por**

```csharp
builder.Services.AddControllers(o => o.ReturnHttpNotAcceptable = true)
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.RespectRequiredConstructorParameters = true;
        o.JsonSerializerOptions.AllowDuplicateProperties = false;
    });
var app = builder.Build();
app.MapControllers();
app.MapGet("/atalho", () => Results.Redirect("/livros/42"));
```

Registre os serviços antes de construir a aplicação. Depois mapeie os controladores e crie um atalho temporário para a página. Não registramos formatador XML. Com `ReturnHttpNotAcceptable` ativo, um pedido que aceita exclusivamente XML para esse objeto receberá 406.

```bash
# Máquina A
./m up
./m curl -si http://feira:8080/atalho
./m curl -si -H 'Accept: application/xml' http://feira:8080/fichas/42
./m curl -si -H 'Accept: application/xml' http://feira:8080/api/livros/42
./m curl -si -H 'Accept: application/xml, application/json;q=0.5' http://feira:8080/fichas/42
```

`-H` inclui o campo entre aspas. A primeira chamada mantém o comportamento usual do curl de não seguir o redirecionamento. Veja `302 Found` e `Location: /livros/42`. A segunda mostra `406 Not Acceptable` e `Vary: Accept`. Se receber uma página já no primeiro pedido, confira se o cliente seguiu o endereço automaticamente.

A terceira chamada mantém o livro e o cabeçalho, muda o caminho e recebe 200 em JSON. A quarta volta à gráfica e oferece uma alternativa de peso menor. Confira 200, `Content-Type: application/json` e `Vary: Accept`. Se o controlador respondesse sempre 406 ao encontrar a palavra XML, acertaria a segunda chamada e erraria a quarta.

E se a gráfica atribuir peso zero ao JSON? Compare com o pedido anterior, alterando somente o peso.

```bash
# Máquina A
./m curl -si -H 'Accept: application/xml, application/json;q=0' http://feira:8080/fichas/42
```

Na bancada desta edição, o controlador ainda responde 200 em JSON. O cliente excluiu esse formato pela preferência, mas o servidor o enviou. O teste de XML sozinho demonstra uma recusa específica. Ele não prova que todas as combinações de pesos serão respeitadas. Antes de imprimir, a gráfica precisa conferir o tipo recebido.

## Separe um erro de rota de um erro de representação

Uma resposta 1xx é informativa e pode anteceder a resposta final. Uma 2xx informa sucesso segundo a semântica da operação. Uma 3xx pode indicar redirecionamento ou que uma representação armazenada continua válida. Uma 4xx aponta um problema na requisição tal como foi atendida. Uma 5xx indica que o servidor falhou ao atender. A classe dá uma primeira direção. A próxima decisão depende do código específico.

| Código | Experimento | Correção a testar |
| --- | --- | --- |
| 404 | Ler o ID 43 | Verificar o identificador e o catálogo consultado |
| 405 | Enviar DELETE à rota de leitura | Examinar `Allow` e revisar a operação |
| 406 | Aceitar só XML onde o servidor oferece JSON | Negociar uma representação disponível |
| 415 | Enviar caracteres de JSON declarando `text/plain` | Declarar e enviar o formato que o endpoint consome |

Observe o sentido da viagem. Em 406 mudamos o que queremos **receber**. Em 415 mudamos o tipo do que estamos **enviando**. Trocar os dois cabeçalhos ao mesmo tempo pode fazer o teste passar sem revelar o erro.

## Construa uma prova para o contrato da gráfica

O teste acompanha o atalho em dois modos. Na primeira passagem controla o redirecionamento. Na segunda deixa o cliente seguir por conta própria. A função de leitura exige exatamente o acordo da gráfica para o livro 42. Outros consumidores poderiam aceitar tipos adicionais, inclusive formatos com sufixo `+json`. Um problema em JSON também pode ser JSON válido sem ser uma ficha.

Leia `Allow` como uma lista de métodos separados por vírgulas. Procurar as três letras de `GET` em qualquer posição aceitaria até `TARGET`. Para comparar o tipo do corpo, separe os parâmetros depois do ponto e vírgula. O tipo `application/problem+jsonp` começa com os mesmos caracteres de `application/problem+json`, mas identifica outra coisa.

**Arquivo `testes/contrato.cjs`**

```js
const assert = require("node:assert/strict")
const base = "http://feira:8080"
const pedir = (rota, opcoes = {}) =>
    fetch(base + rota, { signal: AbortSignal.timeout(5000), ...opcoes })

const tipoDe = r => r.headers.get("content-type")?.split(";")[0].trim().toLowerCase()

async function lerFicha(r) {
    if (r.status !== 200) throw Error("Status " + r.status)
    const tipo = tipoDe(r)
    if (tipo !== "application/json") throw Error("Tipo inesperado " + tipo)
    const livro = await r.json()
    if (livro?.id !== 42 || typeof livro.titulo !== "string" || !livro.titulo.trim())
        throw Error("Estrutura inesperada")
    return livro
}

async function prova() {
    const antiga = await pedir("/atalho", { redirect: "manual" })
    assert.equal(antiga.status, 302)
    assert.equal(antiga.headers.get("location"), "/livros/42")
    const html = await pedir("/atalho")
    assert.equal(html.status, 200)
    assert.ok(html.redirected)
    await assert.rejects(lerFicha(html), /Tipo inesperado text\/html/)
    for (const amostra of [
        { id: 43, titulo: "A terceira margem" },
        { id: 42 },
        { id: 42, titulo: "   " }
    ]) await assert.rejects(lerFicha(Response.json(amostra)), /Estrutura inesperada/)
    console.log("302 seguido de 200 HTML recusado")

    const falta = await pedir("/fichas/43")
    assert.equal(falta.status, 404)
    assert.equal(tipoDe(falta), "application/problem+json")
    const problema = await falta.json()
    assert.equal(problema.status, 404)
    assert.equal(problema.type, "https://feira.test/problemas/ficha-ausente")
    const metodo = await pedir("/fichas/42", { method: "DELETE" })
    assert.equal(metodo.status, 405)
    assert.ok(metodo.headers.get("allow")?.split(",").some(m => m.trim() === "GET"))
    const xml = await pedir("/fichas/42", { headers: { Accept: "application/xml" } })
    assert.equal(xml.status, 406)
    const fixa = await pedir("/api/livros/42", { headers: { Accept: "application/xml" } })
    assert.equal((await lerFicha(fixa)).titulo, "A terceira margem")
    const alternativa = await pedir("/fichas/42", {
        headers: { Accept: "application/xml, application/json;q=0.5" }
    })
    assert.ok(alternativa.headers.get("vary")?.toLowerCase().split(/, */).includes("accept"))
    assert.equal((await lerFicha(alternativa)).titulo, "A terceira margem")

    const enviar = (tipo, body = JSON.stringify({ id: 42 })) =>
        pedir("/fichas/conferir", { method: "POST", headers: { "Content-Type": tipo }, body })
    for (const corpo of ["{}", '{"id":43,"id":42}']) {
        const invalida = await enviar("application/json", corpo)
        assert.equal(invalida.status, 400, "identificador ausente ou duplicado")
        assert.equal((await invalida.json()).status, 400)
    }
    assert.equal((await enviar("application/json", '{"id":43}')).status, 404)
    console.log("XML exclusivo 406, JSON alternativo 200, entrada ambígua 400")
    assert.equal((await enviar("text/plain")).status, 415)
    const certo = await lerFicha(await enviar("application/json"))
    assert.equal(certo.titulo, "A terceira margem")
    console.log("404 405 406 415 conferidos, contrato recuperado")
}
prova().catch(e => { console.error(e); process.exitCode = 1 })
```

```bash
# Máquina A
docker compose run --rm -T dev node testes/contrato.cjs
echo "$?"
```

A linha `302 seguido de 200 HTML recusado` confirma que o segundo pedido teve sucesso e ainda assim entregou o documento errado para o programa. As três respostas criadas por `Response.json` são amostras locais. A primeira tem título e pertence ao livro errado. Na segunda falta o título. Na terceira ele só contém espaços. Se enviássemos o livro 43 sem título, o programa poderia recusar pelo título ausente e nunca conferir o número. Mude uma coisa por vez para enxergar qual regra protegeu a gráfica.

A linha `XML exclusivo 406, JSON alternativo 200, entrada ambígua 400` resume parte das respostas da API. O POST com o número 43 é o controle. Embora a ficha falte, há um único número para pesquisar e por isso esperamos 404. Troque apenas `RespectRequiredConstructorParameters` para `false` em uma cópia, recrie o servidor e repita o teste. O corpo vazio de campos também vai produzir 404. Reponha a exigência, recrie o servidor e confira o 400.

Na linha final, procure `404 405 406 415 conferidos, contrato recuperado` e saída zero.

Se quiser ver o teste proteger a decisão de negociação, numa cópia mude `ReturnHttpNotAcceptable` para `false` e recrie o servidor. A consulta que só aceita XML passa a receber 200 com a alternativa disponível. A asserção de 406 deve falhar. Restaure a configuração e execute de novo.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato" ;;
  contrato) dev node testes/contrato.cjs "$@" ;;
```

```bash
# Máquina A
./m contrato
./m metodos
```

Para o navegador de Lia, o atalho cumpre o prometido. A gráfica deve apontar diretamente para `/fichas/42` e verificar tipo, estrutura e identidade. Um cliente de API que não deveria sair da origem também precisa definir uma política explícita para redirecionamentos. Inspecionar a URL final depois de segui-la pode ser tarde demais para impedir uma solicitação indevida.

## E se o pedido original fosse uma escrita?

1. Compare um redirecionamento 303 depois de um POST com um 307. Consulte as [regras de redirecionamento](https://www.rfc-editor.org/rfc/rfc9110.html#section-15.4). Qual combina com a leitura de um recibo?
2. Um aplicativo escolar recebe HTML de login ao consultar notas com sessão vencida. Descreva o contrato que gostaria de receber e o teste que impediria o HTML de ser exibido como boletim.

### Depois da tentativa

Um 303 permite orientar a leitura de outro recurso, como um recibo. Num redirecionamento automático 307, o método deve ser preservado. Isso pode reenviar o corpo ao novo destino. A operação original e a confiança no destino precisam ser conhecidas antes de permitir esse comportamento.

Na API de notas, uma sessão inválida pode resultar em 401 com o desafio de autenticação apropriado. Ao abrir a página de notas no navegador, o aluno pode continuar sendo redirecionado ao login. Teste os dois clientes separadamente e confira o tipo e a estrutura das respostas de erro e sucesso. Mas antes de cobrar a mudança da equipe da API, confirme se foi ela que gerou a resposta.

## O erro que pertence ao ícone

O navegador recebeu 404 ao buscar o ícone da feira. A chamada da ficha recebeu 200 com uma página de entrada em HTML. Qual evidência você levaria para investigar o título ausente?

**Resposta comentada.** Circule o endereço do pedido que devia trazer a ficha. Siga as mudanças de endereço e confira o tipo da resposta final. Mesmo com o ícone ausente, uma ficha correta poderia mostrar o título. Uma página em HTML não serve à função que espera os dados do livro. A próxima pergunta é quem encaminhou aquela chamada para a página de entrada.

[Voltar ao sumário](Sum%C3%A1rio.md)
