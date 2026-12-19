# 3. Administradora de qual organização

Chegou o relatório da oficina. Bia é administradora. Rui também. Os dois viram `/eu` responder com sucesso. Uma regra como `if (admin)` permitiria que cada um abrisse os arquivos do outro. Que informação deve vir antes da função?

Escreva a matriz sem consultar o código. A organização azul é a escola e a verde é a oficina. Há uma ata de Ana na escola e uma folha de Bia na oficina. Leo ainda não recebeu convite para documento algum.

| Pessoa | Organização | Função | Lista e exportação iniciais |
| --- | --- | --- | --- |
| Ana | azul | Proprietária da ata | Apenas 1 |
| Leo | azul | Colaborador sem convite | Nenhum |
| Rui | azul | Administrador | Apenas 1 |
| Bia | verde | Administradora | Apenas 2 |

## O que sabemos e o que precisamos carregar

Um *claim* é uma afirmação sobre a identidade. O cookie emitido pelo Identity carrega um identificador local. Nosso diretório pequeno associa esse identificador à organização e à função. No laboratório usamos nomes legíveis como chaves imutáveis. Em produção, se a pessoa trocar de nome ou endereço, preserve uma chave interna independente.

A rota sabe que alguém entrou. Só depois de carregar o documento conhecemos a organização, o proprietário e o convite. Essa é a razão para usar [autorização por recurso](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resourcebased?view=aspnetcore-10.0).

**Arquivo `src/Arquivo/Permissions.cs`**

```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

public record Actor(string Id, string Org, bool Admin)
{
    public static Actor? Lookup(string? id) => id switch
    {
        "ana" => new("ana", "azul", false),
        "leo" => new("leo", "azul", false),
        "rui" => new("rui", "azul", true),
        "bia" => new("bia", "verde", true),
        _ => null
    };

    public static Actor? From(ClaimsPrincipal user) =>
        Lookup(user.FindFirstValue(ClaimTypes.NameIdentifier));
}

public record Permission(string Name) : IAuthorizationRequirement
{
    public static readonly Permission Read = new("read");
    public static readonly Permission Export = new("export");
}

public sealed class PaperHandler : AuthorizationHandler<Permission, Paper>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext ctx,
        Permission need, Paper paper)
    {
        var who = Actor.From(ctx.User);
        if (who == null || who.Org != paper.Org) return Task.CompletedTask;
        var controls = who.Admin || who.Id == paper.Owner;
        var granted = need.Name switch
        {
            "read" => controls || who.Id == paper.Guest,
            "export" => controls,
            _ => false
        };
        if (granted) ctx.Succeed(need);
        return Task.CompletedTask;
    }
}
```

Leia a primeira saída do manipulador. Se falta vínculo ou se a organização diverge, a função de administrador nem entra na conta. Nenhuma regra desconhecida ganha acesso. O método marca o requisito como satisfeito apenas nos casos previstos. Este é o único manipulador para o requisito. Se adicionasse outro que também pudesse satisfazê-lo, o retorno sem sucesso do primeiro não impediria o segundo de conceder acesso. Preserve essa fronteira ao ampliar o desenho.

## Teste as portas laterais

**Arquivo `src/Arquivo/Cabinet.cs`**

```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

public static class Cabinet
{
    public static void Seed(Registry db)
    {
        db.Papers.AddRange(
            new Paper { Id = 1, Org = "azul", Owner = "ana", Title = "Ata da escola" },
            new Paper { Id = 2, Org = "verde", Owner = "bia", Title = "Folha da oficina" });
        db.SaveChanges();
    }

    public static void MapPapers(this RouteGroupBuilder group)
    {
        group.MapGet("/{id:int}", async Task<IResult> (int id, ClaimsPrincipal user,
            Registry db, IAuthorizationService auth, CancellationToken ct) =>
        {
            var paper = await db.Papers.FindAsync([id], ct);
            if (paper == null || !(await auth.AuthorizeAsync(user, paper, Permission.Read)).Succeeded)
                return Results.NotFound();
            return Results.Ok(new { paper.Id, paper.Title });
        });
        group.MapGet("", (ClaimsPrincipal user, Registry db, IAuthorizationService auth,
            CancellationToken ct) => Visible(Permission.Read, user, db, auth, ct));
        group.MapGet("/exportar", (ClaimsPrincipal user, Registry db, IAuthorizationService auth,
            CancellationToken ct) => Visible(Permission.Export, user, db, auth, ct));
    }

    private static async Task<IResult> Visible(Permission need, ClaimsPrincipal user, Registry db,
        IAuthorizationService auth, CancellationToken ct)
    {
        if (Actor.From(user) is not { } who) return Results.NotFound();
        var rows = await db.Papers.AsNoTracking().Where(p => p.Org == who.Org)
            .OrderBy(p => p.Id).ToListAsync(ct);
        var output = new List<object>();
        foreach (var paper in rows)
            if ((await auth.AuthorizeAsync(user, paper, need)).Succeeded)
                output.Add(new { paper.Id, paper.Title });
        return Results.Ok(output);
    }
}
```

A consulta de lista restringe a organização no SQL e aplica a operação em cada recurso. A exportação devolve uma coleção JSON própria e pede outra permissão. É possível permitir leitura sem conceder a operação de exportação em massa. Isso não impede alguém de copiar o conteúdo que já pode ler.

Retornamos apenas número e título. Na consulta individual, um documento alheio e um ausente recebem 404 com corpo vazio. É uma decisão para reduzir a exposição de informações. Não provamos equivalência de tempos. Para milhares de documentos, traduza a condição para a consulta e confronte os resultados com a matriz. Paginar antes de filtrar pode produzir páginas incompletas e contagens reveladoras.

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddAccounts();
builder.Services.ConfigureApplicationCookie(o =>
{
```

**Por**

```csharp
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddAccounts();
builder.Services.AddSingleton<IAuthorizationHandler, PaperHandler>();
builder.Services.ConfigureApplicationCookie(o =>
{
```

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
    var db = scope.ServiceProvider.GetRequiredService<Registry>();
    db.Database.EnsureCreated();
}
app.Use(async (ctx, next) =>
```

**Por**

```csharp
    var db = scope.ServiceProvider.GetRequiredService<Registry>();
    db.Database.EnsureCreated();
    if (!db.Papers.Any()) Cabinet.Seed(db);
}
app.Use(async (ctx, next) =>
```

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
app.MapGet("/eu", () => Results.Ok(new { authenticated = true }));
app.MapAccounts();
app.Run();
```

**Por**

```csharp
app.MapGet("/eu", () => Results.Ok(new { authenticated = true }));
app.MapAccounts();
app.MapGroup("/documentos").MapPapers();
app.Run();
```

A semente existe só para o estudo e supõe uma primeira partida por vez. Para cada nova aplicação de teste obtemos as duas linhas originais.

**Arquivo `tests/Checks/ReadingTests.cs`**

```csharp
using System.Net;
using System.Text.Json.Nodes;
using Xunit;

public class ReadingTests
{
    [Theory]
    [InlineData("ana", 1, "Ata da escola")]
    [InlineData("rui", 1, "Ata da escola")]
    [InlineData("bia", 2, "Folha da oficina")]
    [InlineData("leo", 0, "")]
    public async Task LimitesDaPasta(string name, int visible, string title)
    {
        await using var lab = new Lab();
        using var http = lab.Browser();
        var ct = TestContext.Current.CancellationToken;
        using var login = await http.Post("/conta/entrar", await lab.Invite(name));
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);

        var one = new JsonObject { ["id"] = visible, ["title"] = title };
        foreach (var path in new[] { "/documentos", "/documentos/exportar" })
        {
            var items = JsonNode.Parse(await http.GetStringAsync(path, ct))!.AsArray();
            if (visible == 0) Assert.Empty(items);
            else Assert.True(JsonNode.DeepEquals(one, Assert.Single(items)));
        }
        foreach (var id in new[] { 1, 2, 99 })
        {
            using var view = await http.GetAsync($"/documentos/{id}", ct);
            var text = await view.Content.ReadAsStringAsync(ct);
            if (id == visible)
            {
                Assert.Equal(HttpStatusCode.OK, view.StatusCode);
                Assert.True(JsonNode.DeepEquals(one, JsonNode.Parse(text)));
            }
            else
            {
                Assert.Equal(HttpStatusCode.NotFound, view.StatusCode);
                Assert.Empty(text);
            }
        }
    }
}
```

A asserção compara o objeto inteiro. Incluir por engano o endereço de e-mail do dono passa a reprovar a resposta, ainda que o número do documento continue correto. Verifique também o pedido direto de 99, que representa um documento inexistente.

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class ReadingTests --minimum-expected-tests 4
./m only ReadingTests
./m test
```

## Exercício · Quando a lista parece correta

Em uma cópia de `Permissions.cs`, retire apenas a comparação entre as organizações da saída antecipada, mantendo a recusa de uma identidade desconhecida. O filtro de lista continua intacto. Faça sua previsão, execute os quatro casos e restaure o arquivo.

**Resposta comentada.** A lista ainda filtra por organização. O pedido individual de Bia para 1 e o de Rui para 2 chegam à decisão de administrador e passam indevidamente. São os dois casos que denunciam o erro. O [risco de autorização por objeto descrito pela OWASP](https://owasp.org/API-Security/editions/2023/en/0xa1-broken-object-level-authorization/) inclui exatamente essa pergunta sobre o recurso escolhido. No próximo capítulo, o convite de Leo vai separar leitura de exportação.

## Administrar qual pasta?

Rui e Bia têm a mesma função em organizações diferentes. Para testar se a função basta, que informação deve ficar fixa entre os dois pedidos?

**Resposta comentada.** Mantenha a operação e a ata da escola. Mude só a pessoa. Rui administra a escola e pode consultar a ata. Bia administra a oficina e não pode. Depois faça o controle inverso com a folha da oficina. Se trocasse a pessoa e o documento juntos, dois sucessos seriam compatíveis até com um programa que nunca verifica a organização.

**A seguir** · [A última edição de Leo](04%20-%20A%20%C3%BAltima%20edi%C3%A7%C3%A3o%20de%20Leo.md)
