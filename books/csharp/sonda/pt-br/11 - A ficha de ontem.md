# 11. A ficha de ontem

A editora corrigiu o título. Lia continua vendo a versão antiga. O colega dela abre em outra língua e vê o título correto. A equipe limpa o cache do navegador de Lia. A ficha antiga volta. Antes de pedir outro reinício, marque em um desenho todos os lugares em que uma cópia poderia estar esperando.

## O que exatamente estamos guardando?

O capítulo 3 mostrou que o DNS pode guardar a relação entre nome e endereço. Agora o nome e a conexão estão corretos. O que ficou guardado é uma resposta HTTP. Para investigá-la, vamos separar três perguntas.

1. **Posso armazenar?** Uma resposta personalizada não deve ser distribuída a todos por um cache compartilhado. `private` limita o armazenamento aos caches privados, como o do navegador. `no-store` instrui os caches a não armazenar essa troca. Isso não apaga por magia cópias anteriores.
2. **Posso usar agora?** Um `max-age=120` estabelece 120 segundos de frescor. A idade pode incluir tempo já gasto em outro cache. `no-cache` permite armazenar e exige validação antes da reutilização.
3. **Esta cópia serve para este pedido?** O método e o endereço ajudam a localizar a entrada. `Vary: Accept-Language` informa que a escolha também depende desse campo do pedido. Uma cópia em português e uma em inglês precisam ficar separadas.

Neste exercício o intermediário de cache é o [middleware de cache de respostas do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/middleware?view=aspnetcore-10.0). Ele fica no processo do servidor antes do endpoint. O proxy do capítulo 10 não precisa estar ligado. Pense na diferença entre alcançar o Kestrel e executar o código que monta a ficha.

```text
navegador → cache privado → rede → middleware compartilhado → endpoint
              pode parar aqui ↑       ou aqui ↑
```

O cliente que usa uma cópia fresca pode não enviar pedido algum. Quando revalida, envia o validador antigo em `If-None-Match`. Se ainda serve, o servidor responde 304, sem corpo. A aplicação usa o corpo armazenado e atualiza os metadados pertinentes. Se a representação mudou, a resposta 200 carrega um corpo novo.

## Duas marcas com propósitos diferentes

Retome o capítulo 10. Crie uma ficha de mural com três políticas acessíveis por endereços diferentes. A leitura em `/publico` admite armazenamento compartilhado. `/local` guarda a cópia privada. `/validar` força revalidação para reutilizar. As três rotas olham o mesmo valor de negócio.

**Arquivo `Feira/Mural.cs`**

```csharp
using System.Collections.Concurrent;
using Microsoft.Net.Http.Headers;

static class Mural
{
    public static void Mapear(WebApplication app)
    {
        var titulos = new ConcurrentDictionary<Guid, int>();
        const string caminho = "/mural/{lista:guid}";
        app.MapPut(caminho, (Guid lista) =>
        {
            titulos[lista] = 2;
            return Results.NoContent();
        });
        app.MapGet(caminho + "/{perfil}", (Guid lista, string perfil, HttpContext ctx) =>
        {
            int versao = titulos.GetValueOrDefault(lista, 1);
            bool ingles = ctx.Request.Headers.AcceptLanguage.ToString() == "en";
            string idioma = ingles ? "en" : "pt";
            string texto = (versao, ingles) switch
            {
                (1, false) => "A terceira margem",
                (1, true) => "The third bank",
                (2, false) => "A terceira margem revista",
                _ => "The third bank revised"
            };
            var tag = new EntityTagHeaderValue($"\"{idioma}-{versao}\"", true);
            var cab = ctx.Response.Headers;
            cab.ETag = tag.ToString();
            cab.Vary = "Accept-Language";
            cab.CacheControl = perfil switch
            {
                "publico" => "public, max-age=120",
                "local" => "private, max-age=120",
                _ => "private, no-cache"
            };
            cab["X-Execucao"] = Guid.NewGuid().ToString();
            var condicao = ctx.Request.GetTypedHeaders().IfNoneMatch;
            if (condicao?.Any(t => t.Equals(EntityTagHeaderValue.Any) || t.Compare(tag, false)) == true)
                return Results.StatusCode(304);
            return Results.Text(texto);
        });
    }
}
```

`X-Execucao` é um recibo aleatório gerado quando a função de leitura roda. Duas respostas com o mesmo recibo indicam que alguém devolveu uma cópia, sob as condições do teste. `ETag` tem outra função. Ele identifica uma versão da representação e precisa ficar estável quando o conteúdo continua equivalente. Por isso colocamos idioma e versão na etiqueta. Um GUID novo a cada leitura tornaria toda revalidação inútil.

O segundo argumento `true` do construtor cria uma etiqueta fraca, como `W/"pt-1"`. Ela afirma equivalência sem prometer igualdade de cada byte. A comparação de `If-None-Match` admite equivalência fraca. `Compare(tag, false)` expressa essa escolha. `*` corresponde a uma representação existente. Para impedir que uma escrita substitua uma versão alterada por outro usuário, investigue `If-Match` e validadores fortes. Não reutilize automaticamente esta comparação de leitura.

Simplificamos a seleção de idioma para o valor exato `en` e um padrão em português. Um catálogo multilíngue de verdade precisaria lidar com listas, regiões e pesos. Usamos uma etiqueta curta porque só existem duas versões fixas por idioma. Se o texto viesse de vários bancos ou de uma tradução editável, todas as mudanças relevantes precisariam invalidá-la.

**Em `Feira/Program.cs`, substitua**

```csharp
var app = builder.Build();
```

**Por**

```csharp
builder.Services.AddResponseCaching();
var app = builder.Build();
app.UseResponseCaching();
Mural.Mapear(app);
```

O registro adiciona os serviços e encaixa a consulta ao cache antes das rotas. O exercício dura menos que a janela de 120 segundos em condições normais. Cada execução usa outro identificador. Assim restos de experimentos anteriores não precisam ser apagados para obter uma primeira visita.

## Isole os três caminhos

Leia o teste em três partes. No Chromium, consumimos o corpo antes do próximo pedido e fazemos uma terceira consulta forçando recarga. Depois o Node, sem cache HTTP de aplicação configurado, faz pedidos ao mesmo middleware para testar a cópia compartilhada. Por fim, enviamos o validador manualmente. O navegador costuma combinar um 304 com a resposta que já possui e apresentar ao programa uma resposta completa. O cliente de ensaio deixa o 304 visível.

O Chromium também poderia reutilizar uma resposta pública. Para saber se a cópia ficou privada, consulte o mesmo endereço duas vezes pelo Node, fora do cache do navegador. Procure a diretiva `private` e duas marcas distintas.

Uma comparação literal de strings também aceitaria a mesma etiqueta enviada duas vezes. Para distinguir os casos, tente a etiqueta sem `W/`, uma lista que inclua a etiqueta correta e o curinga `*`. A ficha existe, então cada GET deve receber 304 sem corpo. Ao trocar o idioma, volte a enviar apenas a etiqueta portuguesa e espere 200.

**Arquivo `testes/cache.cjs`**

```js
const { chromium } = require("playwright")
const assert = require("node:assert/strict")
const raiz = "http://feira:8080/mural/" + crypto.randomUUID()

async function ler(perfil, headers = {}, mural = raiz) {
    const r = await fetch(mural + "/" + perfil, { headers, signal: AbortSignal.timeout(5000) })
    return { status: r.status, tag: r.headers.get("etag"),
        politica: r.headers.get("cache-control"), vary: r.headers.get("vary"),
        marca: r.headers.get("x-execucao"), texto: await r.text() }
}

async function prova() {
    const browser = await chromium.launch()
    try {
        const aba = await browser.newPage()
        await aba.goto("http://feira:8080/livros/42")
        const [a, b, c] = await aba.evaluate(async url => {
            const marcas = []
            for (const cache of ["default", "default", "reload"]) {
                const r = await fetch(url, { cache })
                await r.text()
                marcas.push(r.headers.get("x-execucao"))
            }
            return marcas
        }, raiz + "/local")
        assert.ok(a && c)
        assert.equal(a, b)
        assert.notEqual(b, c)
    } finally { await browser.close() }

    const primeira = await ler("local")
    const outra = await ler("local")
    assert.equal(primeira.status, 200)
    assert.equal(outra.status, 200)
    assert.ok(primeira.politica?.split(",").some(p => p.trim().toLowerCase() === "private"))
    assert.ok(primeira.marca && outra.marca)
    assert.notEqual(primeira.marca, outra.marca, "O cache compartilhado reutilizou a resposta privada")
    console.log("Chromium reutilizou a resposta privada")
    async function publica(headers, titulo, mural = raiz) {
        const resposta = await ler("publico", headers, mural)
        assert.equal(resposta.status, 200, "A variante pública precisa estar disponível")
        assert.equal(resposta.texto, titulo)
        assert.ok(resposta.marca)
        return resposta
    }
    const ingles = { "Accept-Language": "en" }
    const pt = await publica({}, "A terceira margem")
    assert.equal((await publica({}, pt.texto)).marca, pt.marca)
    const en = await publica(ingles, "The third bank")
    assert.notEqual(en.marca, pt.marca)
    assert.equal((await publica(ingles, en.texto)).marca, en.marca)
    assert.equal((await publica({}, pt.texto)).marca, pt.marca)
    const inicial = await ler("validar")
    assert.equal(inicial.status, 200)
    assert.equal(inicial.texto, "A terceira margem")
    assert.ok(inicial.tag)
    const condicao = { "If-None-Match": inicial.tag }
    const igual = await ler("validar", condicao)
    assert.equal(igual.status, 304)
    assert.equal(igual.texto, "")
    assert.equal(igual.tag, inicial.tag)
    const semPrefixo = inicial.tag.replace(/^W\//, "")
    assert.notEqual(semPrefixo, inicial.tag)
    for (const valor of [semPrefixo, '"outra", ' + inicial.tag, "*"]) {
        const conhecida = await ler("validar", { "If-None-Match": valor })
        assert.equal(conhecida.status, 304)
        assert.equal(conhecida.texto, "")
    }
    const outro = await ler("validar", { ...condicao, "Accept-Language": "en" })
    assert.equal(outro.status, 200)
    assert.equal(outro.texto, "The third bank")
    assert.ok(outro.tag)
    assert.notEqual(outro.tag, inicial.tag)
    const igualEn = await ler("validar", {
        "Accept-Language": "en", "If-None-Match": outro.tag
    })
    assert.equal(igualEn.status, 304)
    assert.equal(igualEn.texto, "")
    assert.equal(igualEn.tag, outro.tag)
    assert.equal((await fetch(raiz, { method: "PUT", signal: AbortSignal.timeout(5000) })).status, 204)
    const mudou = await ler("validar", condicao)
    assert.equal(mudou.status, 200)
    assert.equal(mudou.texto, "A terceira margem revista")
    assert.ok(mudou.tag)
    assert.notEqual(mudou.tag, inicial.tag)
    const revisada = await ler("validar", { "If-None-Match": mudou.tag })
    assert.equal(revisada.status, 304)
    assert.equal(revisada.texto, "")
    assert.equal(revisada.tag, mudou.tag)
    for (const resposta of [inicial, igual, mudou, revisada]) {
        const regras = resposta.politica?.toLowerCase().split(",").map(v => v.trim())
        assert.ok(regras?.includes("private") && regras.includes("no-cache"))
        assert.ok(resposta.vary?.toLowerCase().split(",").some(v => v.trim() === "accept-language"))
    }
    assert.equal((await publica({}, pt.texto)).marca, pt.marca)
    assert.equal((await publica(ingles, en.texto)).marca, en.marca)
    const novo = await ler("publico", { "Cache-Control": "no-cache" })
    assert.equal(novo.status, 200)
    assert.equal(novo.texto, mudou.texto)
    const comum = await ler("publico")
    assert.equal(comum.status, 200)
    assert.equal(comum.texto, novo.texto)
    assert.ok(novo.marca)
    assert.notEqual(novo.marca, pt.marca)
    assert.equal(comum.marca, novo.marca)
    // Neste mural, só o português entrou no cache antes da correção.
    const segundo = "http://feira:8080/mural/" + crypto.randomUUID()
    const anterior = await publica({}, "A terceira margem", segundo)
    assert.equal((await fetch(segundo, { method: "PUT", signal: AbortSignal.timeout(5000) })).status, 204)
    const revista = await publica(ingles, "The third bank revised", segundo)
    const lia = await publica({}, anterior.texto, segundo)
    assert.ok(lia.tag && revista.tag)
    assert.equal(lia.tag, anterior.tag)
    assert.equal(lia.marca, anterior.marca)
    assert.notEqual(revista.marca, lia.marca)
    console.log("Segundo mural:", lia.tag, revista.tag)
    console.log("Vary separou idiomas, 200 → 304 → 200, cópia antiga substituída")
}
prova().catch(e => { console.error(e); process.exitCode = 1 })
```

```bash
# Máquina A
./m up
docker compose run --rm -T dev node testes/cache.cjs
echo "$?"
```

Espere `Chromium reutilizou a resposta privada`, `Vary separou idiomas, 200 → 304 → 200, cópia antiga substituída` e saída zero. Observe como muda o significado de duas respostas aparentemente iguais. Após a revisão, um campo ausente também seria diferente da etiqueta inicial. Por isso exigimos uma nova etiqueta e a enviamos em outra consulta. Espere 304 sem corpo e com a mesma etiqueta revista. Confira também se `Vary` e a política de revalidação continuam presentes.

| Comparação | Observação | Conclusão permitida |
| --- | --- | --- |
| Navegador, duas leituras normais e uma recarga | Marcas A, A, B | O navegador reutilizou uma cópia |
| Node, duas leituras em `/local` | `private` e marcas distintas | O cache compartilhado não serviu a cópia anterior |
| Node, duas leituras públicas | Mesma marca | O middleware pôde responder sem executar a rota |
| Inglês duas vezes, depois português | 200 em todas, títulos corretos e marcas B, B, A se a primeira em português era A | Cada idioma recuperou a sua cópia |
| Validação sem edição | 304 e corpo vazio | Use a representação anterior |
| Pedido em inglês com a etiqueta portuguesa | 200 e `The third bank` | A edição continua a mesma, o idioma mudou |
| Pedido em inglês com a etiqueta inglesa | 304 e corpo vazio | A cópia em inglês pode ser reutilizada |
| Validação após o PUT | 200 e outro ETag | Substitua a representação |
| URL pública logo após o PUT | Texto antigo | Outra chave de cache ainda estava fresca |

Imagine que a etiqueta levasse só o número da edição. O que apareceria para quem trocou o idioma? Um `304` mandaria aproveitar o único texto guardado, ainda em português. `Vary` orienta a seleção da cópia no cache. Ao receber o pedido de validação, a origem também precisa conferir qual representação o leitor tem.

Um 404 vazio também teria texto e marca diferentes da resposta em português. A função `publica` exige sucesso, o título esperado e uma marca presente antes de comparar as visitas.

**Volte ao incidente de Lia.** Nossa prova consultou os dois idiomas antes da correção. Logo depois do PUT, ainda dentro dos 120 segundos, as duas cópias públicas trazem o título antigo. Como fazer só o colega ver a correção sem forçar uma recarga? Desenhe a ordem das visitas antes de continuar.

No segundo mural da prova, confira as etiquetas `W/"pt-1"` e `W/"en-2"`. Em uma lista nova, peça `/publico` apenas em português, faça o PUT e só então peça `/publico` em inglês. A visita inglesa precisa chegar à origem e recebe `The third bank revised`. Consulte de novo em português e confira o título antigo e a marca da primeira visita. Se você consultar o inglês antes do PUT, já terá guardado a versão antiga nos dois idiomas.

Por que a última linha é possível? O PUT ocorreu em `/mural/{lista}`. A outra URI termina em `/publico`. As [regras de invalidação da RFC 9111](https://www.rfc-editor.org/rfc/rfc9111.html#section-4.4) não dão ao intermediário conhecimento de todas as páginas derivadas do mesmo dado. A leitura com `Cache-Control: no-cache` exige a ida adiante e recupera o título revisto. Ainda falta uma pergunta. A pessoa seguinte também recebe a correção sem pedir que a cópia seja conferida? Faça uma leitura comum e compare o título e a marca `X-Execucao`. O título mostra qual texto veio. A marca deve coincidir com a da recarga e diferir da primeira. Se cada visita refizesse o trabalho na origem, o título poderia continuar certo com uma marca nova.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato | proxy" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato | proxy | cache" ;;
  cache) dev node testes/cache.cjs "$@" ;;
```

```bash
# Máquina A
./m cache
./m tela
```

## Faça uma correção parecer invisível

Na cópia, inicie a feira com `./m up` e confirme que `./m cache` passa. Troque apenas `private` por `public` no perfil `local` de `Feira/Mural.cs`. Recrie a feira com `./m up` e rode `./m cache`. Qual verificação falha? Restaure a diretiva e repita os dois comandos antes de continuar.

Na cópia da aula, troque apenas a interpolação `{idioma}-{versao}` por `{idioma}-1`. Recrie a feira e rode `./m cache`. O teste pedirá a ficha editada com a etiqueta antiga e receberá 304 onde esperava 200. O conteúdo novo existe. Foi o metadado que afirmou, incorretamente, que ele não mudou. Reponha a versão, recrie e prove a recuperação.

Para a editora, eu manteria uma janela de frescor para a capa estável e revalidação para uma ficha corrigida com frequência. A segunda escolha ainda requer uma viagem de rede. Ela reduz bytes quando a resposta não mudou. Uma capa com endereço derivado do conteúdo pode permanecer em cache por muito mais tempo, desde que a página que aponta para ela seja atualizada.

## O preço também pode esperar?

1. Repita a prova sem anunciar a variação de idioma no mural. Qual asserção acusa o erro antes de alterar o livro? Restaure a configuração.
2. Uma escola quer guardar o calendário e os boletins dos alunos em uma mesma camada compartilhada. Escreva duas políticas separadas, uma hipótese de vazamento e um ensaio capaz de detectá-lo.

### Depois da tentativa

A primeira leitura em inglês pode trazer o título em português e a mesma marca. A asserção do título acusa a troca antes de compararmos as marcas. O campo `Vary` faz parte da chave de seleção. Para o calendário público, limite a idade e identifique as variantes de escola ou idioma. Para o boletim sensível, proíba armazenamento quando necessário e valide autorização no servidor em cada acesso. Faça consultas alternadas com contas fictícias diferentes e prove que o segundo aluno jamais recebe as notas do primeiro. Cache não substitui autorização.

A próxima visita pode evitar uma transferência de corpo e ainda assim falar com o servidor. Precisa abrir outra conexão para isso?

[Voltar ao sumário](Sum%C3%A1rio.md)
