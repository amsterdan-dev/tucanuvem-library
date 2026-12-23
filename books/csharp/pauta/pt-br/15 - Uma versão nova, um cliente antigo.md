# 15. Uma versão nova, um cliente antigo

O painel novo quer exibir “#42 · Erro ao imprmir” em uma única coluna. O aplicativo instalado nos celulares usa `title` para preencher uma caixa de edição. A equipe sugere devolver o texto pronto em `title`. Todos os testes que exigem uma string continuariam passando. Que título seria gravado quando alguém editasse e salvasse a ficha?

Vamos ensaiar a mudança com o consumidor do capítulo 10. Acompanhe três evidências distintas. O que o documento promete? O que a API envia? O que o cliente antigo consegue fazer com a resposta?

## Guarde a linha de base

Com a etapa 14 rodando, use o terminal B. Execute antes de alterar os fontes.

```bash
# dev B
base=http://127.0.0.1:5094
python3 scripts/cliente.py "$base"
curl -fsS "$base/chamados/42" | jq 'keys'
```

Um servidor recém-iniciado mostra o título com o erro de digitação e a prioridade normal. As propriedades de saída são `closed`, `id`, `priority` e `title`. Deixe o arquivo do cliente intacto. Pare A.

## Adicione uma leitura e preserve a escrita

A geração do documento usa o pacote do ASP.NET Core compatível com a linha do runtime do projeto. Acrescente a referência ao projeto da API.

**Em `src/Pauta.Api/Pauta.Api.csproj`, substitua**

```xml
</Project>
```

**Por**

```xml
  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="10.0.16" />
  </ItemGroup>
</Project>
```

```bash
# Máquina
docker compose exec dev dotnet restore src/Pauta.Api
```

`restore` resolve as dependências declaradas no projeto. A primeira execução pode precisar da rede. O comando equivalente com o encaminhamento livre é `./m dotnet restore src/Pauta.Api`. Não precisamos criar um atalho para cada verbo do SDK.

**Em `src/Pauta.Api/Ticket.cs`, substitua**

```csharp
record Ticket(int Id, string Title, string Priority, bool Closed = false);
```

**Por**

```csharp
record Ticket(int Id, string Title, string Priority, bool Closed = false)
{
    public string Summary => $"#{Id} · {Title}";
}
```

`Summary` é calculada a partir do ID e do título. Uma alteração do título aparece automaticamente nas duas propriedades. O formulário continua enviando apenas `title` e `priority`, os dados de `Edit`. Um cliente antigo tolerante a campos extras consegue ignorar `summary`. Um cliente que rejeita membros desconhecidos pode falhar com a mesma mudança. Lembre-se de que o próprio Pauta aplica uma política assim na entrada.

Mudamos os bytes da leitura. Neste ponto, a aplicação usa memória e recomeça com novas versões. Caso os registros já existissem em uma base persistente, a etiqueta forte precisaria refletir também a mudança de representação. Duas implantações que geram bytes diferentes para a mesma ficha não devem validar as cópias uma da outra com a mesma etiqueta.

## O que o gerador consegue descobrir?

O framework conhece caminhos, métodos e parâmetros declarados. Parte do contrato ainda está escondida dentro de métodos que devolvem `IResult`. Por exemplo, quem lê `Request.Headers` em tempo de execução sabe que o PUT exige `If-Match`. A assinatura com `HttpContext` sozinha não transmite isso ao gerador.

Vamos selecionar as rotas de chamados e complementar o documento em dois níveis. Primeiro descrevemos o esquema de acesso que pode ser usado pelo consumidor. Em seguida, para cada operação, declaramos se ela exige esse esquema e quais cabeçalhos entram ou saem.

**Arquivo `src/Pauta.Api/Contract.cs`**

```csharp
using Microsoft.OpenApi;

static class Contract
{
    public static void AddContract(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.ShouldInclude = d => d.RelativePath?.StartsWith("chamados") == true;
            options.AddDocumentTransformer((doc, _, _) =>
            {
                doc.Info.Title = "Pauta";
                doc.Components ??= new OpenApiComponents();
                doc.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                doc.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                    { Type = SecuritySchemeType.Http, Scheme = "bearer" };
                return Task.CompletedTask;
            });
            options.AddOperationTransformer((op, ctx, _) =>
            {
                var route = ctx.Description.RelativePath!;
                var method = ctx.Description.HttpMethod;
                var hasId = ctx.Description.ParameterDescriptions.Any(p =>
                    p.Name == "id" && p.Source == Microsoft.AspNetCore.Mvc.ModelBinding.BindingSource.Path);
                if (route.EndsWith("/encerramento"))
                {
                    op.Security = [new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", ctx.Document)] = []
                    }];
                }
                else if (method == "PUT")
                {
                    Header(op, "If-Match", true);
                    Header(op, "If-None-Match", false);
                }
                else if (method == "POST") Header(op, "Idempotency-Key", false);
                else if (method == "GET" && hasId)
                {
                    Header(op, "If-Match", false);
                    Header(op, "If-None-Match", false);
                }

                if (op.Responses is { } responses)
                {
                    if (responses.TryGetValue("201", out var created))
                        Output(created, "Location");
                    if (responses.TryGetValue("200", out var ok) && hasId)
                        Output(ok, "ETag");
                }
                return Task.CompletedTask;
            });
        });
    }

    private static void Header(OpenApiOperation op, string name, bool required)
    {
        op.Parameters ??= [];
        op.Parameters.Add(new OpenApiParameter
        {
            In = ParameterLocation.Header, Name = name, Required = required,
            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
        });
    }

    private static void Output(IOpenApiResponse response, string name)
    {
        if (response is OpenApiResponse item)
        {
            item.Headers ??= new Dictionary<string, IOpenApiHeader>();
            item.Headers[name] = new OpenApiHeader
                { Schema = new OpenApiSchema { Type = JsonSchemaType.String } };
        }
    }
}
```

Siga uma chamada no código. Para o PUT, `Header` adiciona `If-Match` à lista de parâmetros com `Required` verdadeiro. Para o GET de um item, `Output` procura a resposta `200` já declarada e nela descreve `ETag`. São direções diferentes. Marcar `Bearer` no documento orienta o cliente. A exigência efetiva continua na política de autorização da rota de encerramento.

Procure o parâmetro de rota `id` nos metadados. Uma descrição pode conservar a restrição `{id:int}`, enquanto outra mostra `{id}`. Buscar apenas a segunda grafia pode deixar a operação sem a descrição da etiqueta. A seleção do encerramento pelo sufixo da rota é barata aqui e frágil a renomeações. Se o catálogo crescer, prefira selecionar por metadados explícitos e mantenha um teste da superfície publicada. Veja a [geração nativa de OpenAPI](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi?view=aspnetcore-10.0) e os [transformadores de documento e operação](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/customize-openapi?view=aspnetcore-10.0).

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
var app = builder.Build();
```

**Por**

```csharp
builder.Services.AddContract();
var app = builder.Build();
```

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
app.Run();
```

**Por**

```csharp
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.Run();
```

O registro habilita o serviço. O mapeamento expõe o JSON em Development. O `v1` no endereço identifica o documento. Adicionar esse nome não muda as rotas dos chamados nem soluciona uma incompatibilidade.

## Descreva os dois pontos de entrada

Substitua os arquivos a seguir. Antes de colar, procure três promessas nas duas versões. Uma criação responde com chamado e `201`. Uma leitura pode revalidar com `304`. Uma edição com versão antiga pode receber `412`.

**Arquivo `src/Pauta.Api/Routes.cs`**

```csharp
static class Routes
{
    public static void MapTickets(this WebApplication app)
    {
        var group = app.MapGroup("/chamados");
        group.MapGet("/", (int? after, int? limit, string? priority, Actions service, HttpContext ctx) =>
            service.List(after, limit, priority, ctx.Request.Query))
            .Produces<Page>().ProducesProblem(400);
        group.MapGet("/{id:int}", (int id, Actions service, HttpContext ctx) =>
            service.Get(id, ctx))
            .Produces<Ticket>().Produces(304).ProducesProblem(400).ProducesProblem(404).ProducesProblem(412);
        group.MapPost("/", (Edit edit, Actions service, HttpContext ctx) =>
            service.Create(edit, ctx))
            .AddEndpointFilter<TraceEndpoint>()
            .Produces<Ticket>(201).ProducesProblem(400).ProducesProblem(409)
            .ProducesProblem(415).ProducesProblem(422);
        group.MapPut("/{id:int}", (int id, Edit edit, Actions service, HttpContext ctx) =>
            service.Replace(id, edit, ctx))
            .Produces(204).ProducesProblem(400).ProducesProblem(404).ProducesProblem(409)
            .ProducesProblem(412).ProducesProblem(415).ProducesProblem(422).ProducesProblem(428);
        group.MapPost("/{id:int}/encerramento", (int id, Actions service) =>
            service.Close(id))
            .RequireAuthorization("encerrar")
            .Produces(204).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404);
    }
}
```

**Arquivo `src/Pauta.Api/TicketsController.cs`**

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("chamados")]
public sealed class TicketsController(Actions service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<Page>(200)]
    [ProducesResponseType(400)]
    public IResult List([FromQuery] int? after, [FromQuery] int? limit, [FromQuery] string? priority) =>
        service.List(after, limit, priority, Request.Query);

    [HttpGet("{id:int}")]
    [ProducesResponseType<Ticket>(200)]
    [ProducesResponseType(304), ProducesResponseType(400)]
    [ProducesResponseType(404), ProducesResponseType(412)]
    public IResult Get(int id) => service.Get(id, HttpContext);

    [TraceAction]
    [HttpPost]
    [ProducesResponseType<Ticket>(201)]
    [ProducesResponseType(400), ProducesResponseType(409)]
    [ProducesResponseType(415), ProducesResponseType(422)]
    public IResult Create([FromBody] Edit edit) => service.Create(edit, HttpContext);

    [HttpPut("{id:int}")]
    [ProducesResponseType(204), ProducesResponseType(400)]
    [ProducesResponseType(404), ProducesResponseType(409), ProducesResponseType(412)]
    [ProducesResponseType(415), ProducesResponseType(422), ProducesResponseType(428)]
    public IResult Replace(int id, [FromBody] Edit edit) => service.Replace(id, edit, HttpContext);

    [HttpPost("{id:int}/encerramento")]
    [Authorize(Policy = "encerrar")]
    [ProducesResponseType(204), ProducesResponseType(401)]
    [ProducesResponseType(403), ProducesResponseType(404)]
    public IResult Close(int id) => service.Close(id);
}
```

Compare `Produces<Ticket>(201)` com `ProducesResponseType<Ticket>(201)`. Ambos fornecem metadados. Trocar só o número no atributo do controller deixaria o comportamento da criação intacto e o documento errado. Também há diferenças de precisão. Um status isolado no controller descreve menos que um esquema de erro completo. A extensão `errors` do nosso `422` e as regras sobre chaves e versões ainda precisam de exemplos e testes.

## Abra o documento como um consumidor

Execute `./m run` em A. No terminal B guarde o documento localmente. Com `jq`, as chaves que contêm barras ou chaves literais são acessadas entre colchetes.

```bash
# dev B
base=http://127.0.0.1:5094
doc=$(mktemp)
curl -fsS "$base/openapi/v1.json" -o "$doc"
jq '.info.title, (.paths | keys)' "$doc"
jq '.paths["/chamados/{id}"].put | .parameters, (.responses | keys)' "$doc"
jq '.paths["/chamados/{id}/encerramento"].post.security' "$doc"
curl -fsS "$base/chamados/42" | jq '{title,summary}'
python3 scripts/cliente.py "$base"
```

Espere três caminhos. Listar e criar usam o mesmo caminho com verbos diferentes. Na edição, procure `If-Match` obrigatório, `412` e `428`. O consumidor antigo deve imprimir a mesma linha do início. Repita com `./m mvc`. Pergunte o que precisaria mudar no teste se houvesse um segundo esquema de autenticação.

## Faça a documentação participar da revisão

**Em `scripts/http.sh`, substitua**

```bash
echo 'OK — 429 durante o trabalho, vaga livre após cancelamento.'
```

**Por**

```bash
echo 'OK — 429 durante o trabalho, vaga livre após cancelamento.'

call 200 GET /openapi/v1.json
jq -e '
  .paths as $p |
  $p["/chamados"].post.responses["201"].headers.Location and
  $p["/chamados/{id}"].get.responses["200"].headers.ETag and
  $p["/chamados/{id}"].get.responses["412"] and
  ($p["/chamados/{id}"].get.parameters | any(.name=="If-Match" and (.required|not))) and
  ($p["/chamados/{id}"].put.parameters | any(.name=="If-None-Match" and (.required|not))) and
  $p["/chamados/{id}"].put.responses["412"] and
  $p["/chamados/{id}"].put.responses["428"] and
  ($p["/chamados/{id}"].put.parameters | any(.name=="If-Match" and .required)) and
  ($p["/chamados/{id}/encerramento"].post.security[0] | has("Bearer")) and
  (.components.securitySchemes.Bearer | .type=="http" and .scheme=="bearer") and
  ($p | keys == ["/chamados", "/chamados/{id}", "/chamados/{id}/encerramento"])
' "$body" >/dev/null || {
    echo "Confira caminhos, respostas, cabeçalhos e autenticação em /openapi/v1.json." >&2
    exit 1
}
call 200 GET /chamados/42
jq -e '.summary | startswith("#42")' "$body" >/dev/null
echo 'OK — documento e resposta verificados.'
```

`./m test` verifica fatos pontuais do documento e passa o consumidor antigo pelas duas APIs. A primeira condição do `jq` detecta, por exemplo, a perda de `Location` na descrição de criação. O teste de criação do capítulo 10 continua verificando se esse endereço funciona de verdade.

## Exercício · Uma quebra que conserva o tipo

Prepare uma cópia de estudo como no capítulo 11. No terminal exclusivo da cópia, exporte `COMPOSE_PROJECT_NAME=pauta-contraprova-15` e `PAUTA_HTTP_PORT=15095`, se livres. Rode `./m up` e confirme o sucesso inicial de `./m test`. Retire apenas `.ProducesProblem(412)` do PUT minimal. Confira o trecho de `MapPut` com `docker compose exec dev cat /work/src/Pauta.Api/Routes.cs`. Rode `./m test` e procure a indicação do documento na rodada minimal. Restaure o trecho, repita a suíte, execute `./m down` na cópia e feche esse terminal. Se a suíte continuar verde, confira no capítulo 8 a condição que envolve `AddControllers`. Quando as descrições de MVC entram também no processo minimal, elas podem encobrir a retirada do 412. Confirme o modo pelo filtro da resposta e confira, separadamente, as respostas do PUT em `/openapi/v1.json`. Agora imagine manter `title` como string, mas passar a incluir o número no início, como sugeriu a equipe.

**Resposta comentada.** A primeira mudança quebra a conferência do documento, embora uma edição antiga continue recebendo `412`. Na segunda, o consumidor simples aceita a string. Uma prova melhor cria um chamado, lê a ficha e confere que `title` corresponde exatamente ao texto enviado. A suíte já faz essa comparação com “Fila parada”. Isso protege uma expectativa semântica que o tipo sozinho não expressa.

Para uma mudança incompatível, descubra quais consumidores ainda dependem do formato, ofereça uma transição em que ambos funcionem e defina como medir a migração antes de retirar o antigo. O resultado deste exercício vale para o cliente que executamos. Ainda falta testar uma mudança na outra ponta do sistema. O que acontece se o primeiro e o segundo pedido chegarem a processos diferentes?

**A seguir** · [Duas instâncias e uma base comum](16%20-%20Duas%20inst%C3%A2ncias%20e%20uma%20base%20comum.md)
