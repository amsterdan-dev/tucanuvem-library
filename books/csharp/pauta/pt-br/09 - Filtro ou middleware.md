# 9. Filtro ou middleware?

Precisamos contar quantos formulários de abertura chegaram incompletos. Uma colega propõe colocar um contador no início da função `Create`. Outra propõe um filtro. Um terceiro quer contar tudo que chega ao servidor. Os três números vão coincidir?

Antes de editar, desenhe a sequência de um POST com título vazio e de outro cujo JSON termina no meio. Em qual deles existe um objeto `Edit` para examinar?

## Marque quem viu o pedido

No capítulo 2 colocamos um identificador na resposta antes de chamar o próximo middleware. Agora vamos acrescentar uma pista somente nos caminhos de criação. Em Minimal APIs usamos um filtro de endpoint. Em MVC, um filtro de ação.

**Arquivo `src/Pauta.Api/TraceFilters.cs`**

```csharp
using Microsoft.AspNetCore.Mvc.Filters;

sealed class TraceEndpoint : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext ctx,
        EndpointFilterDelegate next)
    {
        ctx.HttpContext.Response.Headers["X-Pauta-Filtro"] = "endpoint";
        return await next(ctx);
    }
}

sealed class TraceAction : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext ctx)
    {
        ctx.HttpContext.Response.Headers["X-Pauta-Filtro"] = "action";
    }
}
```

O primeiro recebe um contexto de invocação e uma função para continuar. Ele pode inspecionar os argumentos e devolver um resultado antecipado. Aqui só escreve um cabeçalho e aguarda o próximo componente. O segundo substitui o gancho que roda antes da ação. Atributos podem ser reutilizados. Evite guardar informação de uma requisição em campos do atributo.

Ligue cada filtro ao destino que queremos observar.

**Em `src/Pauta.Api/Routes.cs`, substitua**

```csharp
        group.MapPost("/", (Edit edit, Actions service) => service.Create(edit));
```

**Por**

```csharp
        group.MapPost("/", (Edit edit, Actions service) => service.Create(edit))
            .AddEndpointFilter<TraceEndpoint>();
```

**Em `src/Pauta.Api/TicketsController.cs`, substitua**

```csharp
    [HttpPost]
```

**Por**

```csharp
    [TraceAction]
    [HttpPost]
```

Um middleware continua adequado para identificar a requisição inteira ou medir tempo, mesmo se não houver uma ação selecionada. Um filtro pode depender das particularidades da invocação. A política de acesso continua sendo responsabilidade da autorização. Duplicá-la num filtro em cada estilo de API abriria espaço para divergência.

## Quatro pedidos, três fronteiras

Inicie `./m run` na máquina. Rode o bloco em B. Depois pare o processo, use `./m mvc` e repita os mesmos pedidos.

```bash
# dev B
base=http://127.0.0.1:5094
curl -i "$base/chamados" --json '{"title":"Tinta","priority":"normal"}'
curl -i "$base/chamados" --json '{"title":" ","priority":"normal"}'
curl -i "$base/chamados" --json '{"title":'
curl -i "$base/ausente" --json '{}'
```

| Caso | HTTP | `X-Pauta-Id` | `X-Pauta-Filtro` |
| --- | --- | --- | --- |
| Documento válido | 201 | Sim | `endpoint` ou `action` |
| Objeto legível com título vazio | 422 | Sim | `endpoint` ou `action` |
| Corpo interrompido | 400 | Sim | Ausente no ensaio |
| Caminho desconhecido | 404 | Sim | Ausente |

No segundo caso, a função do filtro já rodou quando `Rules` recusa o título. No terceiro, a leitura falhou antes da nossa pista. Se a equipe contasse apenas o que chegou ao filtro, perderia tentativas que sequer formaram um objeto.

## Um 400 por outra razão

Até onde podemos generalizar? A leitura do corpo e a conversão de um parâmetro de consulta percorrem caminhos diferentes. Vamos executar um programa isolado com `pagina=2` e `pagina=abc`. Ele inicia uma API na porta que o sistema escolher, faz dois pedidos em sequência e conta as entradas no filtro. O contador é local a esse experimento com um cliente sequencial.

Crie `laboratorio` ao lado de `src`. O arquivo usa o SDK Web. A diretiva de compilação mantém o teste no caminho gerenciado comum. O nível de log deixa os resultados fáceis de ler. A configuração de binding é a mesma do livro.

**Arquivo `laboratorio/Filtro.cs`**

```csharp
#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false
var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Error);
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
var app = builder.Build();
app.Urls.Add("http://127.0.0.1:0");
var count = 0;
app.MapGet("/fila", (int pagina) => Results.Text(pagina.ToString()))
   .AddEndpointFilter(async (ctx, next) =>
   {
       count++;
       return await next(ctx);
   });
await app.StartAsync();
using var client = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(app.Urls.Single()) };
foreach (var value in new[] { "2", "abc" })
{
    count = 0;
    using var response = await client.GetAsync("/fila?pagina=" + value);
    Console.WriteLine($"{value} HTTP {(int)response.StatusCode} filtro={count}");
}
await app.StopAsync();
```

Primeiro execute em B, com o SDK da bancada.

```bash
# dev B
dotnet run --file laboratorio/Filtro.cs
```

Na máquina, o equivalente é `docker compose exec dev dotnet run --file laboratorio/Filtro.cs` ou `./m dotnet run --file laboratorio/Filtro.cs`. Para trocar somente o SDK, rode os dois containers descartáveis abaixo na máquina. Montamos a pasta do arquivo para leitura, fora da árvore do `global.json` que fixa o SDK da aplicação. Os artefatos vão para uma pasta temporária do container. `--init` administra os subprocessos e `--rm` descarta o container quando o programa termina.

```bash
# Máquina
for sdk in 10.0.405 11.0.101; do
  echo "$sdk"
  docker run --init --rm --user 1000:1000 -e HOME=/tmp \
    -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 \
    -v "$PWD/laboratorio:/fonte:ro" -w /tmp \
    "mcr.microsoft.com/dotnet/sdk:$sdk" dotnet run --file /fonte/Filtro.cs
done
```

Nos dois SDKs observamos o mesmo resultado.

```text
2 HTTP 200 filtro=1
abc HTTP 400 filtro=1
```

O filtro foi chamado inclusive diante da falha de conversão. Isso não prova que o handler recebeu um inteiro válido. O framework já pode ter marcado `400` e impedir a execução do handler. Compare a [documentação de filtros e falhas de binding](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/min-api-filters?view=aspnetcore-11.0#filters-and-parameter-binding-failures) com a entrada de JSON truncado do Pauta. Mudamos a origem do dado. A conclusão vale para as entradas e opções medidas. Não é um teste de compatibilidade da aplicação inteira com a versão 11.

## Exercício · A métrica da recepção

Se a equipe quer a proporção de pedidos POST que falham por validação dos campos, que eventos formam o numerador e o denominador? Uma requisição a uma rota inexistente deve contar?

Antes de continuar, retire da conta qualquer rota diferente da criação. Nos três pedidos da tabela, escreva duas frações. Qual é a proporção de recusas de campos entre todas as tentativas? E entre as que entregaram um objeto legível?

**Conferência.** Recebemos três tentativas, duas chegaram ao filtro e uma foi recusada pelo conteúdo. A primeira taxa é 1/3 e a segunda é 1/2. O objeto recusado pode ter vários campos incorretos. Conte a requisição uma única vez. O ensaio separado com `pagina=abc` impede generalizar a ausência da marca para todo erro 400.

**Resposta comentada.** Uma definição possível usa todas as tentativas no endpoint de criação como denominador e os `422` dessa operação como numerador. Registre o resultado depois do processamento, usando a rota selecionada. Assim erros de leitura continuam visíveis no denominador. Se a pergunta for sobre objetos legíveis, ajuste explicitamente a população. A rota inexistente não pertence ao cadastro. Não registre os títulos nem tokens como dimensões da métrica.

**A seguir** · [Uma suíte para os dois hosts](10%20-%20Uma%20su%C3%ADte%20para%20os%20dois%20hosts.md)
