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

**Arquivo `testes/cache.cjs`**

```js
const { chromium } = require("playwright")
const assert = require("node:assert/strict")
const raiz = "http://feira:8080/mural/" + crypto.randomUUID()

async function ler(perfil, headers = {}) {
    const r = await fetch(raiz + "/" + perfil, { headers, signal: AbortSignal.timeout(5000) })
    return { status: r.status, tag: r.headers.get("etag"),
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
        console.log("Chromium reutilizou a resposta privada")
    } finally { await browser.close() }

    const pt = await ler("publico")
    assert.ok(pt.marca)
    assert.equal((await ler("publico")).marca, pt.marca)
    const en = await ler("publico", { "Accept-Language": "en" })
    assert.notEqual(en.marca, pt.marca)
    assert.notEqual(en.texto, pt.texto)
    const inicial = await ler("validar")
    assert.equal(inicial.status, 200)
    assert.ok(inicial.tag)
    const condicao = { "If-None-Match": inicial.tag }
    const igual = await ler("validar", condicao)
    assert.equal(igual.status, 304)
    assert.equal(igual.texto, "")
    assert.equal(igual.tag, inicial.tag)
    assert.equal((await fetch(raiz, { method: "PUT" })).status, 204)
    const mudou = await ler("validar", condicao)
    assert.equal(mudou.status, 200)
    assert.notEqual(mudou.tag, inicial.tag)
    assert.match(mudou.texto, /revista/)
    assert.equal((await ler("publico")).texto, pt.texto)
    const novo = await ler("publico", { "Cache-Control": "no-cache" })
    assert.equal(novo.texto, mudou.texto)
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

Espere `Chromium reutilizou a resposta privada`, `Vary separou idiomas, 200 → 304 → 200, cópia antiga substituída` e saída zero. Observe como muda o significado de duas respostas aparentemente iguais.

| Comparação | Observação | Conclusão permitida |
| --- | --- | --- |
| Navegador, duas leituras normais e uma recarga | Marcas A, A, B | Uma cópia privada atendeu a segunda leitura |
| Node, duas leituras públicas | Mesma marca | O middleware pôde responder sem executar a rota |
| Consulta em inglês | Outra marca e outro texto | A variante anterior não serviu |
| Validação sem edição | 304 e corpo vazio | Use a representação anterior |
| Validação após o PUT | 200 e outro ETag | Substitua a representação |
| URL pública logo após o PUT | Texto antigo | Outra chave de cache ainda estava fresca |

Por que a última linha é possível? O PUT ocorreu em `/mural/{lista}`. A outra URI termina em `/publico`. As [regras de invalidação da RFC 9111](https://www.rfc-editor.org/rfc/rfc9111.html#section-4.4) não dão ao intermediário conhecimento de todas as páginas derivadas do mesmo dado. A leitura com `Cache-Control: no-cache` exige a ida adiante e recupera o título revisto. Alterar o valor na memória não é uma estratégia de invalidação.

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

Na cópia da aula, troque apenas a interpolação `{idioma}-{versao}` por `{idioma}-1`. Recrie a feira e rode `./m cache`. O teste pedirá a ficha editada com a etiqueta antiga e receberá 304 onde esperava 200. O conteúdo novo existe. Foi o metadado que afirmou, incorretamente, que ele não mudou. Reponha a versão, recrie e prove a recuperação.

Para a editora, eu manteria uma janela de frescor para a capa estável e revalidação para uma ficha corrigida com frequência. A segunda escolha ainda requer uma viagem de rede. Ela reduz bytes quando a resposta não mudou. Uma capa com endereço derivado do conteúdo pode permanecer em cache por muito mais tempo, desde que a página que aponta para ela seja atualizada.

## O preço também pode esperar?

1. Repita a prova sem anunciar a variação de idioma no mural. Qual asserção acusa o erro antes de alterar o livro? Restaure a configuração.
2. Uma escola quer guardar o calendário e os boletins dos alunos em uma mesma camada compartilhada. Escreva duas políticas separadas, uma hipótese de vazamento e um ensaio capaz de detectá-lo.

### Depois da tentativa

O teste da versão inglesa pode receber a mesma marca do português. O campo `Vary` faz parte da chave de seleção. Para o calendário público, limite a idade e identifique as variantes de escola ou idioma. Para o boletim sensível, proíba armazenamento quando necessário e valide autorização no servidor em cada acesso. Faça consultas alternadas com contas fictícias diferentes e prove que o segundo aluno jamais recebe as notas do primeiro. Cache não substitui autorização.

A próxima visita pode evitar uma transferência de corpo e ainda assim falar com o servidor. Precisa abrir outra conexão para isso?

[Voltar ao sumário](Sum%C3%A1rio.md)
