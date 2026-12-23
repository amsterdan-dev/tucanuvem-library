# 5. O corpo que a API recusou

Na recepção, a tela mostra “erro ao abrir chamado”. Na fila de suporte há três relatos parecidos. Um telefone enviou texto puro, um navegador cortou o JSON e um importador mandou o título vazio. O servidor deveria responder igual nos três casos?

Trace uma linha entre **conseguir construir o objeto** e **aceitar a intenção**. O framework precisa identificar o formato e ligar os dados aos parâmetros. Esse processo é chamado de *binding*. O Pauta precisa decidir se aquele objeto serve para abrir ou editar um chamado.

## Comece pelas recusas que a equipe entende

Um título só de espaços não identifica o incidente. A prioridade deve ser `normal` ou `urgente`, exatamente com essas grafias. Vamos medir o tamanho com [`string.Length`](https://learn.microsoft.com/en-us/dotnet/api/system.string.length?view=net-10.0). O limite inicial é 80 unidades UTF-16. A letra A ocupa uma unidade. O emoji 🐸 ocupa duas.

Agora imagine que o importador mande `"A\u0000B"`. Ao ler o JSON, o programa encontra três unidades. Entre as letras há um caractere de código zero, chamado **NUL**. É diferente de omitir o título, enviar `null` ou digitar o algarismo `0`. A memória do programa consegue guardar esse caractere. A [coluna de texto do PostgreSQL](https://www.postgresql.org/docs/18/datatype-character.html) que vamos usar no capítulo 16 o recusa. O cliente precisa saber qual campo corrigir, seja qual for o lugar onde a ficha será guardada.

Para poupar viagens de ida e volta, vamos devolver todos os campos que precisam de correção na mesma resposta.

Nos próximos capítulos haverá mudanças pequenas em arquivos existentes. Em **Em …, substitua**, localize o bloco exibido e troque-o pelo bloco **Por** logo abaixo. Não cole ambos. **Arquivo** continua indicando o arquivo inteiro. Pare A antes de editar.

**Arquivo `src/Pauta.Api/Rules.cs`**

```csharp
using Microsoft.Extensions.Options;

sealed class Limits
{
    public int MaxTitle { get; set; } = 80;
}

sealed class Rules(IOptions<Limits> options)
{
    public IResult? Check(Edit edit)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(edit.Title) || edit.Title.Length > options.Value.MaxTitle)
            errors["title"] = [$"Informe um título com até {options.Value.MaxTitle} unidades UTF-16."];
        else if (edit.Title.Contains('\0'))
            errors["title"] = ["Retire o caractere nulo do título."];
        if (edit.Priority is not ("normal" or "urgente"))
            errors["priority"] = ["Escolha normal ou urgente."];
        return errors.Count == 0 ? null : Results.ValidationProblem(errors, statusCode: 422);
    }
}
```

`Check` produz uma recusa ou devolve `null` quando pode continuar. Escolhemos `422` para conteúdo interpretado que viola uma regra de entrada. Uma API também poderia usar `400` para validação. O que interessa à nossa tela é poder identificar os campos de maneira estável. `string.Length` conta unidades UTF-16. Um símbolo visível pode ocupar duas ou mais unidades. Se o produto prometer “80 caracteres visíveis”, precisamos combinar outra forma de contagem.

O validador já conhece um tipo HTTP. A vantagem é escrever pouca infraestrutura nesta vertical de API. Se um consumidor de fila também precisar da regra, separe a produção do dicionário de erros da criação da resposta HTTP.

## Decida quando a configuração deve falhar

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
var app = builder.Build();
```

**Por**

```csharp
builder.Services.AddOptions<Limits>()
    .BindConfiguration("Pauta")
    .Validate(x => x.MaxTitle is >= 1 and <= 200, "MaxTitle deve estar entre 1 e 200.")
    .ValidateOnStart();
builder.Services.AddSingleton<Rules>();
builder.Services.Configure<Microsoft.AspNetCore.Routing.RouteHandlerOptions>(
    options => options.ThrowOnBadRequest = false);
var app = builder.Build();
```

`BindConfiguration("Pauta")` liga as propriedades de `Limits` à seção de mesmo nome. `IOptions<Limits>` fornece a configuração durante a vida da aplicação. `ValidateOnStart` desloca um erro do primeiro pedido para a partida. Uma instância com limite impossível não deve anunciar que está pronta. `ThrowOnBadRequest = false` permite observar as respostas de binding do framework em Development sem transformar cada erro de conversão em uma exceção lançada pelo manipulador de rotas. [Options no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/options?view=aspnetcore-10.0)

Agora diga ao compilador que o remetente pode omitir campos. É o ponto em que ainda não podemos confiar no JSON recebido.

**Arquivo `src/Pauta.Api/Ticket.cs`**

```csharp
using System.Text.Json.Serialization;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
record Edit(string? Title, string? Priority);
record Ticket(int Id, string Title, string Priority);
```

O atributo restringe somente o objeto de entrada. A propriedade extra `id` pode revelar um cliente que tentou escolher a identidade do recurso. Vamos rejeitá-la, em vez de deixar o cliente acreditar que teve efeito. Na leitura, veremos outra estratégia para evoluir o contrato.

Ajuste as duas construções do registro depois da validação.

**Em `src/Pauta.Api/TicketStore.cs`, substitua**

```csharp
            var item = new Ticket(++lastId, edit.Title, edit.Priority);
```

**Por**

```csharp
            var item = new Ticket(++lastId, edit.Title!, edit.Priority!);
```

**Em `src/Pauta.Api/TicketStore.cs`, substitua**

```csharp
            tickets[id] = new(id, edit.Title, edit.Priority);
```

**Por**

```csharp
            tickets[id] = new(id, edit.Title!, edit.Priority!);
```

`!` suprime um aviso do compilador. Nenhum teste adicional é gerado. A segurança desse trecho depende de todas as entradas passarem por `Check`. Se alguém chamar o armazenamento diretamente, essa suposição pode falhar. Ao estudar domínio, vale comparar com um tipo de comando que só pode nascer válido.

## Uma regra para as duas escritas

Tire as decisões de criação e substituição das lambdas de roteamento. Na próxima etapa, o cliente continuará recebendo os mesmos erros mesmo quando trocarmos a forma de expor essas operações.

**Arquivo `src/Pauta.Api/Actions.cs`**

```csharp
sealed class Actions(TicketStore db, Rules rules)
{
    public IResult Get(int id) =>
        db.Find(id) is { } ticket ? Results.Ok(ticket) : Results.NotFound();

    public IResult Create(Edit edit)
    {
        if (rules.Check(edit) is { } error) return error;
        var saved = db.Create(edit);
        return TypedResults.Created($"/chamados/{saved.Id}", saved);
    }

    public IResult Replace(int id, Edit edit)
    {
        if (rules.Check(edit) is { } error) return error;
        return db.Replace(id, edit) ? Results.NoContent() : Results.NotFound();
    }
}
```

Registre `Actions` por requisição. Hoje ele não guarda dados de quem chamou. O escopo é uma escolha de composição. Imagine que amanhã ele receba também o `RequestStamp` do capítulo 3. Se fosse singleton, tentaria conservar um serviço que pertence a uma requisição além do fim dela. Com `Actions` no escopo do pedido, duas chamadas podem usar identificadores diferentes e ainda consultar o mesmo armazenamento singleton.

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
var app = builder.Build();
```

**Por**

```csharp
builder.Services.AddScoped<Actions>();
var app = builder.Build();
```

**Arquivo `src/Pauta.Api/Routes.cs`**

```csharp
static class Routes
{
    public static void MapTickets(this WebApplication app)
    {
        var group = app.MapGroup("/chamados");
        group.MapGet("/{id:int}", (int id, Actions service) => service.Get(id));
        group.MapPost("/", (Edit edit, Actions service) => service.Create(edit));
        group.MapPut("/{id:int}", (int id, Edit edit, Actions service) => service.Replace(id, edit));
    }
}
```

Leia o POST da esquerda para a direita. Um parâmetro complexo vem do JSON. O outro é um serviço registrado. O servidor decide de onde vem cada argumento antes de entrar na função. Confira o [binding em Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/parameter-binding?view=aspnetcore-10.0).

## Descubra até onde o pedido chegou

Em A use `./m run`. Em B, faça uma previsão por comando. O corpo truncado termina propositalmente nos dois pontos.

```bash
# dev B
u=http://127.0.0.1:5094/chamados
curl -i "$u" -H 'Content-Type: text/plain' -d texto
curl -i "$u" --json '{"title":'
curl -i "$u" --json '{"id":9,"title":"Papel","priority":"normal"}'
curl -i "$u" --json '{"title":"  ","priority":"alta"}'
curl -i "$u" --json '{"title":"A\u0000B","priority":"normal"}'
curl -i "$u" --json '{"title":"Papel","priority":"normal"}'
```

| O que chegou | HTTP | Qual decisão explica o resultado |
| --- | --- | --- |
| Texto puro | 415 | O tipo de mídia não atende à leitura de JSON |
| Documento truncado | 400 | O parser não completa o objeto |
| Campo adicional | 400 | O contrato de leitura recusa o membro desconhecido |
| Dois valores inadequados | 422 | `Check` encontrou duas falhas no mesmo objeto |
| Título com NUL | 422 | `errors.title` pede que o cliente retire esse caractere |
| Dados aceitos | 201 | É possível abrir a URL devolvida |

Para comprovar a fronteira, acrescente temporariamente `Console.WriteLine("Validando");` como primeira instrução de `Check`. Repita a sequência e conte as ocorrências em A. Espere três. Remova a linha. No pedido com NUL, as aspas simples preservam a barra invertida até o cliente enviar o texto. É o leitor de JSON na API que interpreta `\u0000`. Tente outra vez com `"A0B"` e confira o `201`.

## Exercício · O limite é inclusivo?

Pare a API. Abra um Bash em A e rode com uma configuração que só vale para o processo iniciado nessa linha. No nome da variável, dois sublinhados separam a seção da propriedade.

```bash
# dev A
Pauta__MaxTitle=5 dotnet run --project src/Pauta.Api --no-launch-profile -- --urls http://0.0.0.0:5094
```

```bash
# dev B
curl -i "$u" --json '{"title":"Papel","priority":"normal"}'
curl -i "$u" --json '{"title":"Papéis","priority":"normal"}'
```

**Resposta comentada.** Cinco unidades entram, seis são recusadas. O limite é inclusivo porque o código usa `>`. Troque o valor da variável para zero e tente iniciar outra vez depois de parar A. Procure `MaxTitle deve estar entre 1 e 200` antes de procurar um erro de rede no cliente. Reinicie sem a variável para voltar ao padrão. A forma livre na máquina também aceita `./m dotnet run --project src/Pauta.Api --no-launch-profile -- --urls http://0.0.0.0:5094 --Pauta:MaxTitle=5`. Nesse caso o valor vem da linha de comando da aplicação.

## Dois erros no mesmo formulário

Um título em branco e uma prioridade desconhecida chegaram juntos. Quantos pedidos falharam? Quantas correções o cliente precisa apresentar?

**Resposta comentada.** Uma resposta 422 corresponde a um pedido. A coleção de erros aponta dois campos. Somar os campos para calcular o percentual de requisições rejeitadas pode levar o painel a exibir mais de 100%.

**A seguir** · [Erros que o cliente entende](06%20-%20Erros%20que%20o%20cliente%20entende.md)
