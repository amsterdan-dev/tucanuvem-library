# 7. Quem pode encerrar o chamado?

O estoque resolveu o problema da impressora. Bruno quer tirar o chamado da fila de pendências. Ana pode fazer isso em nome da equipe. Bruno pode consultar e editar, mas não encerrar. Ocultar o botão na tela resolve o problema para quem envia HTTP diretamente?

Vamos provar três situações com o mesmo endereço e o mesmo corpo vazio. O servidor precisa distinguir uma identidade ausente, uma identidade conhecida sem permissão e uma pessoa autorizada.

## Proteja a transição, inclusive pelo caminho antigo

Criaremos `POST /chamados/{id}/encerramento`. O cliente pede que o servidor execute uma transição. O servidor preserva o chamado como registro do atendimento. Um DELETE sugeriria que o item deixa de ter uma representação consultável. Um campo `closed` livre no DTO permitiria contornar a regra pelo PUT.

**Em `src/Pauta.Api/Ticket.cs`, substitua**

```csharp
record Ticket(int Id, string Title, string Priority);
```

**Por**

```csharp
record Ticket(int Id, string Title, string Priority, bool Closed = false);
```

Pense na primeira versão de `Replace`. Ela criava um objeto novo só com os valores editáveis. Com o valor padrão de `Closed`, atualizar o título reabriria um chamado por acidente. Agora confirme o estado anterior dentro da mesma seção crítica que altera o registro.

**Em `src/Pauta.Api/TicketStore.cs`, substitua**

```csharp
    public bool Replace(int id, Edit edit)
    {
        lock (gate)
        {
            if (!tickets.ContainsKey(id)) return false;
            tickets[id] = new(id, edit.Title!, edit.Priority!);
            return true;
        }
    }
```

**Por**

```csharp
    public int Close(int id)
    {
        lock (gate)
        {
            if (!tickets.TryGetValue(id, out var current)) return 404;
            tickets[id] = current with { Closed = true };
            return 204;
        }
    }

    public int Replace(int id, Edit edit)
    {
        lock (gate)
        {
            if (!tickets.TryGetValue(id, out var current)) return 404;
            if (current.Closed) return 409;
            tickets[id] = new(id, edit.Title!, edit.Priority!);
            return 204;
        }
    }
```

Repetir o encerramento mantém o resultado. Para uma edição comum, `409 Conflict` significa que o estado atual não permite a operação. Autorizar alguém é uma decisão diferente de aceitar uma transição. A primeira depende da identidade e do acesso concedido. A segunda continua valendo para quem pode acessar o recurso.

**Em `src/Pauta.Api/Actions.cs`, substitua**

```csharp
        return db.Replace(id, edit) ? Results.NoContent() : Missing();
    }
```

**Por**

```csharp
        return Outcome(db.Replace(id, edit));
    }

    public IResult Close(int id) => Outcome(db.Close(id));

    private static IResult Outcome(int status) => status switch
    {
        204 => TypedResults.NoContent(),
        404 => Missing(),
        409 => Results.Problem(statusCode: 409, title: "Chamado encerrado."),
        _ => throw new InvalidOperationException("Resultado inesperado.")
    };
```

Neste primeiro desenho os inteiros do armazenamento expressam HTTP. Isso torna os retornos fáceis de rastrear, mas vincula a implementação a uma tabela de códigos. Se o mesmo caso de uso precisar atender outro protocolo, um resultado com nomes como `Encerrado` ou `Ausente` pode ser traduzido na borda. Guarde essa decisão para o fechamento do livro.

## Monte duas identidades de laboratório

Autenticação identifica a pessoa a partir de uma credencial. Autorização verifica se a identidade satisfaz uma política. Para isolar a segunda pergunta, vamos simular a primeira. **Use somente dados fictícios.** O exercício permite escolher uma das duas identidades em uma requisição local. Isso seria inadequado em um login real.

**Arquivo `src/Pauta.Api/Access.cs`**

```csharp
using System.Net;
using System.Security.Claims;

static class Access
{
    public static void AddAccess(this IServiceCollection services)
    {
        services.AddAuthentication("Pauta").AddBearerToken("Pauta");
        services.AddAuthorizationBuilder().AddPolicy("encerrar", policy =>
            policy.RequireAuthenticatedUser().RequireRole("supervisor"));
    }

    public static void MapLab(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;
        app.MapPost("/laboratorio/sessoes/{perfil}", IResult (string perfil, HttpContext ctx) =>
        {
            var ip = ctx.Connection.RemoteIpAddress;
            if (ip is null || !IPAddress.IsLoopback(ip)
                || perfil is not ("leitor" or "supervisor"))
                return Results.NotFound();

            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Role, perfil)], "Pauta");
            return Results.SignIn(new ClaimsPrincipal(identity), authenticationScheme: "Pauta");
        });
    }
}
```

`AddBearerToken` registra o esquema chamado `Pauta`. `SignIn` dá ao manipulador desse esquema uma identidade com uma declaração de papel, uma *role*. O manipulador fornece um token opaco protegido pelo ASP.NET Core. O cliente deve tratá-lo como uma credencial e não precisa decodificá-lo. A palavra `Bearer` indica como apresentar o token. O formato aqui é próprio do ASP.NET Core, distinto de um JWT. [Tokens da API de identidade](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-10.0)

A função `MapLab` só registra a simulação em Development, só aceita conexões de loopback e restringe os perfis. Por isso o cliente do laboratório roda em **dev B**, dentro da mesma rede local do processo. Não exponha essa simulação em uma rede pública. O exercício termina na autorização. Uma aplicação com pessoas reais precisa obter identidades de um emissor confiável, proteger o transporte e tratar expiração e revogação.

Registre os serviços antes da construção do host.

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
var app = builder.Build();
```

**Por**

```csharp
builder.Services.AddAccess();
var app = builder.Build();
```

Coloque os componentes depois do roteamento. O primeiro lê a credencial e pode preencher `HttpContext.User`. O seguinte consulta a política do endpoint selecionado.

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
app.MapTickets();
```

**Por**

```csharp
app.UseAuthentication();
app.UseAuthorization();
app.MapLab();
app.MapTickets();
```

A regra fica associada à operação específica. A rota de criação, o GET e o PUT seguem públicos neste laboratório.

**Em `src/Pauta.Api/Routes.cs`, substitua**

```csharp
    }
```

**Por**

```csharp
        group.MapPost("/{id:int}/encerramento", (int id, Actions service) => service.Close(id))
            .RequireAuthorization("encerrar");
    }
```

Leia `RequireAuthorization("encerrar")` junto com o registro em `Access.cs`. Se o papel aceito mudar, há um lugar para ajustar a decisão. [Autorização por políticas](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/policies?view=aspnetcore-10.0)

## Tente encerrar três vezes

Reinicie a API. Crie um item novo para não encerrar o 42 que será usado mais adiante.

```bash
# dev B
base=http://127.0.0.1:5094
dados='{"title":"Impressora liberada","priority":"normal"}'
id=$(curl -fsS "$base/chamados" --json "$dados" | jq -er .id)
item="$base/chamados/$id"
curl -i -X POST "$item/encerramento"
curl -sS "$item" | jq .closed
```

Espere `401` e `false`. O cliente ainda não apresentou uma credencial aceita. No mesmo terminal, guarde os valores nas variáveis sem imprimi-los. `jq -er` devolve o texto da propriedade e falha se faltar um valor válido. Evite o modo de rastreamento do shell em sessões com credenciais.

```bash
# dev B
leitor=$(curl -fsS -X POST "$base/laboratorio/sessoes/leitor" | jq -er .accessToken)
chefe=$(curl -fsS -X POST "$base/laboratorio/sessoes/supervisor" | jq -er .accessToken)
curl -i -X POST "$item/encerramento" -H "Authorization: Bearer $leitor"
curl -sS "$item" | jq .closed
curl -i -X POST "$item/encerramento" -H "Authorization: Bearer $chefe"
curl -sS "$item" | jq .closed
```

O leitor recebe `403`. O servidor reconheceu a identidade e recusou a operação. O supervisor recebe `204` e uma consulta posterior mostra `true`. Repetir o POST como supervisor também deve produzir `204`. Se o resultado voltar a ser `401`, confira se perdeu a sessão B ou se o token expirou. Emita de novo no mesmo laboratório.

## Exercício · Contorne o botão

Tente alterar a prioridade do item encerrado por PUT. Depois tente mandar `closed` junto com os campos aceitos. São a mesma falha?

```bash
# dev B
curl -i -X PUT "$item" --json '{"title":"Impressora liberada","priority":"urgente"}'
curl -i -X PUT "$item" --json '{"title":"Outro","priority":"urgente","closed":false}'
curl -sS "$item" | jq .
unset leitor chefe
```

**Resposta comentada.** Na etapa atual o primeiro corpo é legível, mas a operação conflita com o estado e recebe `409`. O segundo nem passa pela leitura do DTO e recebe `400`. No GET, confira que o chamado continua encerrado, com prioridade `normal` e o título “Impressora liberada”. No capítulo 12 o primeiro pedido também precisará da versão lida no GET. A pergunta sobre quem pode editar cada chamado em uma organização com várias equipes exigiria uma política que examinasse o recurso e o usuário juntos.

## Uma consulta antes da intervenção

Como mostrar que a tentativa de Bruno não encerrou o chamado mesmo que a resposta tenha sido 403?

**Resposta comentada.** Comece com um chamado aberto. Leia a ficha logo depois da tentativa proibida, antes do pedido de Ana. Exija que continue aberta. Se a primeira conferência ocorrer só depois da intervenção permitida, encontrar a ficha fechada não dirá quem mudou o estado.

**A seguir** · [Do endpoint ao controller](08%20-%20Do%20endpoint%20ao%20controller.md)
