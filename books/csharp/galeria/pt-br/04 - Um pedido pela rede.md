# 4. Um pedido pela rede

Até aqui a pessoa que fazia o pedido estava na mesma sala de quem o atendia. O guia agora envia a pergunta por uma conexão HTTP. Como distinguir um erro de endereço de um campo que a galeria não conhece?

## Desenhe os dois envelopes

O primeiro contém método, endereço, cabeçalhos e corpo HTTP. O segundo é um objeto JSON que carrega o documento GraphQL. No caminho de volta, o status informa o resultado da conversa HTTP. Leia também o corpo para saber se os campos foram resolvidos.

```json
{"query":"{ destaque { titulo } }"}
```

## Um documento correto na embalagem errada

Duas equipes enviam os mesmos bytes. O aplicativo declara `application/json`. Um teste feito com uma ferramenta de terminal manda `text/plain`. Se a primeira coisa que fizermos for chamar o desserializador, ambos podem dar certo. Daqui a um mês um intermediário troca o cabeçalho e ninguém percebe que o cliente parou de cumprir o contrato.

Uma Minimal API que recebe `HttpContext` pode ler o fluxo diretamente. Escolhemos essa saída porque o adaptador GraphQL controla a leitura, inclusive a das variáveis. Com essa liberdade vem a responsabilidade de verificar o formato **antes** de entregar o corpo ao leitor. Usamos [`HasJsonContentType`](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.http.httprequestjsonextensions.hasjsoncontenttype?view=aspnetcore-10.0) para reconhecer tipos JSON, incluindo o sufixo estruturado `+json`. O subconjunto da aula usa corpos em UTF-8. Se a política pública aceitar somente um tipo exato ou exigir uma codificação específica, valide esses parâmetros também.

Anote a primeira camada que pode decidir. Um pedido declarado como texto recebe **415**. Um pedido declarado JSON com a chave incompleta recebe **400**. Uma consulta com campo inexistente pode passar por ambas as barreiras e receber um documento com erros do executor. `Content-Type` descreve o que veio. `Accept` indica o que o cliente aceita receber. O [rascunho GraphQL sobre HTTP](https://graphql.github.io/graphql-over-http/draft/) discute também negociação da resposta. Este adaptador reduzido não a implementa por completo.

## Faça a viagem completa em aulas/04.cs

Veja `Servidor` e `Cliente` em `Base.cs`. A porta zero deixa o sistema operacional escolher uma porta livre no endereço de retorno. O cliente descobre o endereço depois da partida. As duas pontas ficam no contêiner, mas cada byte do pedido passa pelo servidor ASP.NET Core.

Registre com [MapPost](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-10.0) uma rota para o corpo JSON. Leia a requisição com o serializador da biblioteca. Rejeite texto malformado antes da execução. Reaproveite o executor do capítulo 2 e deixe o ASP.NET Core serializar a árvore resultante uma só vez na saída. Se devolvesse uma string JSON como outro valor JSON, a tela receberia aspas e barras extras.

```csharp
static partial class Galeria
{
    record Pedido(string Query, Dictionary<string, object?>? Variables = null);
    static void Mapear(WebApplication app, ISchema esquema,
        IEnumerable<GraphQL.Validation.IValidationRule>? regras = null)
    {
        app.MapPost("/graphql", async (HttpContext ctx) => {
            if (!ctx.Request.HasJsonContentType())
                return TypedResults.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            var leitor = new GraphQLSerializer();
            GraphQL.Transport.GraphQLRequest? req;
            try
            {
                req = await leitor.ReadAsync<GraphQL.Transport.GraphQLRequest>(
                    ctx.Request.Body, ctx.RequestAborted);
            }
            catch (JsonException) { return Results.BadRequest(); }
            if (string.IsNullOrWhiteSpace(req?.Query) || req.OperationName != null)
                return Results.BadRequest();
            var json = await Executar(esquema, req.Query, req.Variables, ctx.RequestServices, regras);
            return Results.Json(json);
        });
    }

    public static async Task Aula04(bool erro, string[] args)
    {
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("destaque", Etiqueta()).Resolve(_ => obras[0]);
        using var esquema = new Schema { Query = raiz };
        await using var app = Servidor();
        Mapear(app, esquema);
        using var http = await Cliente(app);
        const string documento = "{ destaque { titulo } }";
        var corpo = JsonSerializer.Serialize(new Pedido(documento), JsonSerializerOptions.Web);
        using var texto = await http.PostAsync("/graphql", new StringContent(corpo, Encoding.UTF8, "text/plain"));
        Exigir(texto.StatusCode == HttpStatusCode.UnsupportedMediaType, "recusar JSON servido como texto");
        using var invalida = await http.PostAsync("/graphql", new StringContent("{", Encoding.UTF8, "application/json"));
        Exigir(invalida.StatusCode == HttpStatusCode.BadRequest, "recusar JSON incompleto");
        using var resposta = await http.PostAsJsonAsync(erro ? "/rest" : "/graphql",
            new Pedido(documento));
        Console.WriteLine($"HTTP {(int)resposta.StatusCode}");
        static async Task<bool> Destaque(HttpResponseMessage r)
        {
            if (r.StatusCode != HttpStatusCode.OK) return false;
            var objeto = await r.Content.ReadFromJsonAsync<JsonNode>();
            return objeto?["errors"] is null &&
                (string?)objeto?["data"]?["destaque"]?["titulo"] == "Vento";
        }
        Exigir(await Destaque(resposta), "enviar o pedido à rota de consulta");
        using var outro = await http.PostAsync("/graphql",
            new StringContent(corpo, Encoding.UTF8, "application/vnd.galeria+json"));
        Exigir(await Destaque(outro), "reconhecer o sufixo JSON");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 04 aula
docker compose run --rm -T dev bash montar 04 erro

./m aula 04
./m erro 04
docker compose run --rm -T dev bash validar 04
```

## Identifique onde a falha ocorreu

A primeira tentativa leva JSON bem formado como texto e exige 415. A segunda manda uma chave sem fechamento. A resposta deve ser 400. Na variante defeituosa, o documento completo vai para `/rest` e encontra 404. Na versão boa, a rota é `/graphql`, a resposta é 200 e `data.destaque.titulo` contém exatamente `Vento`. Procurar a palavra no texto todo aceitaria até uma mensagem de erro que citasse a obra. Repetimos a consulta com `application/vnd.galeria+json` para conferir que o sufixo estruturado também funciona neste adaptador.

Na constante `documento` de `Aula04` troque `titulo` por `titlo`. Rode `./m aula 04`. Procure o erro de seleção, `HTTP 200` e a falha da prova de destaque. Restaure `titulo` e repita a aula. Nosso adaptador devolve um corpo com `errors` mesmo quando o transporte termina em 200. A asserção sobre Vento continua importante. Para um cliente de verdade, interprete a estrutura, como faremos na inauguração.

## Delimite o adaptador

Esta bancada implementa um subconjunto para um documento de uma operação por chamada. Não aceita o parâmetro `operationName` para escolher entre operações e usa `application/json` na resposta. Compare com o [guia de transporte](https://graphql.org/learn/serving-over-http/) e a [proposta GraphQL sobre HTTP](https://graphql.github.io/graphql-over-http/draft/). Para uma API externa, trate negociação de conteúdo, autenticação, limites do corpo, cancelamento em toda a cadeia e o formato de erros. Evite registrar respostas completas com dados de visitantes. Aqui imprimimos apenas dados fictícios.

O próximo pedido muda de obra a cada toque. Vamos preservar a forma da pergunta enquanto o valor muda.

---

[Quem resolve cada campo](03%20-%20Quem%20resolve%20cada%20campo.md) · [Sumário](Sum%C3%A1rio.md) · [Variáveis, apelidos e erros](05%20-%20Vari%C3%A1veis%2C%20apelidos%20e%20erros.md)
