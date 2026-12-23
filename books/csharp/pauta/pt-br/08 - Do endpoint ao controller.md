# 8. Do endpoint ao controller

Uma equipe que usa controllers quer aproveitar as regras do Pauta. Ela aceita trocar a forma de escrever os endpoints. A equipe do aplicativo móvel põe uma condição. “Se eu trocar o servidor, o aplicativo continua funcionando?”

Podemos discutir preferências por horas. Vamos escolher uma prova. A mesma criação deve devolver um `Location` consultável. O mesmo formulário inválido deve indicar quais campos precisam de correção. As mesmas credenciais devem levar à mesma decisão.

## Quando escolher cada entrada

Para uma nova API HTTP, a [recomendação do ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/apis?view=aspnetcore-10.0) é começar pelas Minimal APIs. O Pauta já expressa método, caminho e operação com um grupo de rotas. Acrescentar uma classe por hábito obrigaria a equipe a aprender novas convenções sem resolver uma dificuldade do balcão.

Agora imagine que o suporte já use um `IModelBinder` em várias APIs MVC. Esse componente ensina ao framework como montar um argumento a partir do pedido. Se a equipe precisar preservar as mesmas conversões, vale comparar o custo de reutilizá-lo em controllers com o de refazer e testar essas conversões para Minimal APIs. Vamos manter as duas entradas como experimento. No capítulo 11, até uma consulta com o mesmo filtro duas vezes vai exigir uma decisão compartilhada.

## Um binário, duas partidas

Vamos iniciar o mesmo programa em dois modos. Em `minimal` ele mapeia as rotas do grupo. Em `mvc` ele descobre as ações do controller. Não mapeie os dois conjuntos ao mesmo tempo na mesma aplicação. Há verbos e caminhos iguais.

```text
MapGroup e lambdas  ───┐
                        ├── Actions → Rules e TicketStore
Controller e ações ────┘
```

O diagrama representa dependências de código. Se iniciarmos dois processos, eles vão usar as mesmas classes e cada processo terá sua própria memória. É possível verificar o mesmo contrato nos dois sem que um veja os dados do outro. Mais tarde vamos exigir também o compartilhamento dos registros.

Comece pelo controller. Leia os atributos antes de ler as chamadas internas.

**Arquivo `src/Pauta.Api/TicketsController.cs`**

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("chamados")]
public sealed class TicketsController(Actions service) : ControllerBase
{
    [HttpGet("{id:int}")]
    public IResult Get(int id) => service.Get(id);

    [HttpPost]
    public IResult Create([FromBody] Edit edit) => service.Create(edit);

    [HttpPut("{id:int}")]
    public IResult Replace(int id, [FromBody] Edit edit) => service.Replace(id, edit);

    [HttpPost("{id:int}/encerramento")]
    [Authorize(Policy = "encerrar")]
    public IResult Close(int id) => service.Close(id);
}
```

`ControllerBase` fornece recursos de uma API HTTP sem pedir suporte à renderização de páginas. `[Route]` dá o prefixo. Cada atributo de método acrescenta o verbo e, quando necessário, o restante do caminho. `[FromBody]` torna explícita a origem do DTO. `[ApiController]` ativa convenções como a resposta automática quando há erro no estado do modelo. A política continua se chamando `encerrar`. Observe onde ela foi ligada à ação. [APIs com controllers](https://learn.microsoft.com/en-us/aspnet/core/web-api/?view=aspnetcore-10.0)

As ações retornam `IResult` para compartilhar a mesma implementação de respostas. Uma API escrita inteiramente com MVC poderia usar `ActionResult<T>` e seus formatadores. Aqui queremos variar uma coisa de cada vez. A decisão também significa que `Actions` conhece HTTP. Um segundo adaptador de transporte poderia justificar separar as decisões dos resultados HTTP.

### Deixe explícita a superfície pública

O controller é público. O compilador rejeitaria uma assinatura pública que exigisse um parâmetro menos acessível. Torne público o tipo de entrada. Mantenha o atributo de serialização existente.

**Em `src/Pauta.Api/Ticket.cs`, substitua**

```csharp
record Edit(string? Title, string? Priority);
```

**Por**

```csharp
public record Edit(string? Title, string? Priority);
```

Exponha a classe de ações, mantendo os tipos do construtor internos à aplicação.

**Em `src/Pauta.Api/Actions.cs`, substitua**

```csharp
sealed class Actions(TicketStore db, Rules rules)
{
```

**Por**

```csharp
public sealed class Actions
{
    private readonly TicketStore db;
    private readonly Rules rules;

    internal Actions(TicketStore db, Rules rules) => (this.db, this.rules) = (db, rules);
```

O container precisa saber como criar esse objeto com construtor interno. Forneça uma fábrica que resolve suas duas dependências dentro do escopo atual. Uma alternativa seria tornar públicos todos os tipos envolvidos no construtor. A fábrica limita esse compromisso ao ponto de composição.

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
builder.Services.AddScoped<Actions>();
```

**Por**

```csharp
builder.Services.AddScoped(sp => new Actions(
    sp.GetRequiredService<TicketStore>(), sp.GetRequiredService<Rules>()));
var host = builder.Configuration["Pauta:Host"] ?? "minimal";
if (host == "mvc") builder.Services.AddControllers();
```

O registro `AddControllers` prepara os serviços do MVC. Faça isso apenas na variante que vai usá-los. Registrar controllers também permite descobrir as descrições das ações. No capítulo 15 elas poderiam aparecer no documento da outra API. O mapeamento é uma decisão separada e seleciona os caminhos que vão responder. Se o valor estiver incorreto, falhe na partida para que um erro de digitação não escolha a implementação errada.

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
app.MapTickets();
```

**Por**

```csharp
if (host == "mvc") app.MapControllers();
else if (host == "minimal") app.MapTickets();
else throw new InvalidOperationException("Pauta:Host deve ser minimal ou mvc.");
```

## Procure a diferença que o status esconde

Faça o build e rode `./m run`. Abra B com `./m shell`. Use a mesma entrada que produziu dois erros no capítulo 5. O comando seguinte mostra apenas a parte da resposta que a tela usa.

```bash
# dev B
base=http://127.0.0.1:5094
invalido='{"title":" ","priority":"alta"}'
curl -sS "$base/chamados" --json "$invalido" | jq '{status, errors}'
```

Pare A. Na máquina, inicie a outra implementação com o comando completo. O argumento depois de `--` define a chave lida pelo programa. A porta se mantém, então as variáveis de B continuam úteis.

```bash
# Máquina
docker compose exec dev dotnet run --project src/Pauta.Api --no-launch-profile -- --urls http://0.0.0.0:5094 --Pauta:Host=mvc
```

Repita a chamada em B. No laboratório com ASP.NET Core 10.0.16, a primeira configuração de `Results.ValidationProblem` chegou ao cliente com `422` nos dois hosts. No caminho pelo controller, não recebemos o dicionário `errors`. Para a pessoa que precisa corrigir o título, essa diferença é importante. Compare primeiro o JSON completo com `curl -i`. Um membro ausente aparece como `null` na projeção de `jq`.

Troque o retorno da regra por um problema que declare a extensão exigida pelo cliente. Faça a mudança mesmo que a sua versão já exponha o dicionário no primeiro ensaio.

**Em `src/Pauta.Api/Rules.cs`, substitua**

```csharp
        return errors.Count == 0 ? null : Results.ValidationProblem(errors, statusCode: 422);
```

**Por**

```csharp
        return errors.Count == 0 ? null : Results.Problem(
            title: "Revise os campos.", statusCode: 422,
            extensions: new Dictionary<string, object?> { ["errors"] = errors });
```

O que aceitamos como equivalente? Campos como `traceId` podem variar. A tela depende de `status`, `errors.title` e `errors.priority`. O teste deve pedir essas propriedades explicitamente.

## Torne simples a troca de implementação

Com o servidor parado, acrescente o ramo abaixo ao `case` de `m` imediatamente antes de `help|-h|--help)`. Acrescente a descrição antes da linha final `HELP`. Essa convenção vale para os próximos acréscimos.

**Acrescente em `m`**

```sh
    mvc)    sem_argumentos "$@"
            dev dotnet run --project src/Pauta.Api --no-launch-profile -- --urls http://0.0.0.0:5094 --Pauta:Host=mvc ;;
```

**Ajuda de `m`**

```text
  mvc                   Executar a variante com controllers
```

Use `./m mvc` em A. Em B confira os campos, agora com um comando que sinaliza falha quando eles não existem.

```bash
# dev B
curl -sS "$base/chamados" --json "$invalido" |
  jq -e '.status==422 and (.errors.title | length)>0 and (.errors.priority | length)>0'
```

Pare A e rode `./m run`. Repita a verificação. Espere `true` em ambos.

## Exercício · Um cliente trocou de servidor

Crie um chamado pelo host MVC. Pare o processo e abra o host minimal. Consulte o endereço que acabou de receber. Um `404` nessa experiência demonstra que um dos dois violou o contrato?

**Resposta comentada.** Você trocou a implementação e reiniciou o armazenamento. Reiniciar duas vezes a mesma implementação também perderia os dados. Para comparar o comportamento, crie e consulte em cada processo separadamente. Para provar persistência, repita a troca com um armazenamento compartilhado no capítulo 16. Uma experiência útil precisa distinguir essas duas hipóteses.

**A seguir** · [Filtro ou middleware?](09%20-%20Filtro%20ou%20middleware.md)
