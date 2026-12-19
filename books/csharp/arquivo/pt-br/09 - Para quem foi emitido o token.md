# 9. Para quem foi emitido o token

O programa que prepara o relatório diário não é Ana. Ele não deve guardar uma cópia da sessão de Ana. Precisa comprovar a própria identidade e receber uma permissão delimitada para a API.

Nesta etapa separamos duas portas. `/documentos` continua usando o cookie e a proteção antifalsificação. `/api/documentos` exigirá um token de acesso do provedor do laboratório. O título, o convite e o proprietário continuam submetidos à mesma decisão por recurso.

## Comece pelo destinatário

**Em `src/Arquivo/Arquivo.csproj`, substitua**

```xml
    <PackageReference Include="Microsoft.AspNetCore.Identity.EntityFrameworkCore" Version="10.0.16" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.16" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <PackageReference Include="Microsoft.AspNetCore.Identity.EntityFrameworkCore" Version="10.0.16" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.16" />
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.16" />
    <PackageReference Include="Microsoft.Bcl.Cryptography" Version="10.0.16" />
  </ItemGroup>
</Project>
```

A compilação desta edição detectou o alerta [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) em uma dependência indireta. A referência explícita a `Microsoft.Bcl.Cryptography` fixa a versão corrigida usada na bancada. Confira a cadeia após atualizar pacotes.

```bash
# Máquina
docker compose exec dev dotnet restore src/Arquivo
docker compose exec dev dotnet list src/Arquivo package --vulnerable --include-transitive
```

O segundo comando inclui as dependências que não escrevemos diretamente. Leia o resultado à luz das fontes disponíveis naquela execução. A ausência de avisos conhecidos é uma verificação limitada.

**Arquivo `src/Arquivo/Tokens.cs`**

```csharp
using Microsoft.AspNetCore.Authentication.JwtBearer;

public static class Tokens
{
    public const string Issuer = "https://issuer:8443/realms/arquivo";

    public static void AddAccessTokens(this IServiceCollection services)
    {
        services.AddAuthentication().AddJwtBearer(options =>
        {
            options.Authority = Issuer;
            options.Audience = "arquivo-api";
            options.IncludeErrorDetails = false;
            options.MapInboundClaims = false;
            var rules = options.TokenValidationParameters;
            rules.AuthenticationType = "Arquivo.Access";
            rules.ValidateIssuer = true;
            rules.ValidIssuer = Issuer;
            rules.ValidateAudience = true;
            rules.ValidateLifetime = true;
            rules.RequireSignedTokens = true;
            rules.ValidateIssuerSigningKey = true;
            rules.ValidAlgorithms = ["RS256"];
            rules.ClockSkew = TimeSpan.FromSeconds(20);
        });
        services.AddAuthorization(options =>
        {
            foreach (var (policy, scope) in new[] { ("reader", "arquivo.ler"), ("writer", "arquivo.editar") })
                options.AddPolicy(policy, rule => rule
                    .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                    .RequireAuthenticatedUser()
                    .RequireClaim("typ", "Bearer")
                    .RequireAssertion(ctx => ctx.User.FindAll("scope")
                        .Any(c => c.Value.Split(' ').Contains(scope, StringComparer.Ordinal))));
        });
    }
}
```

O [manipulador JWT do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0) obtém os metadados e as chaves públicas a partir da autoridade configurada. Observe as perguntas da validação.

- Quem emitiu este token? `iss` deve coincidir com a autoridade configurada.
- Ele foi emitido para esta API? `aud` precisa incluir `arquivo-api`.
- A assinatura corresponde a uma chave válida e ao algoritmo aceito? A janela de validade permite este uso agora?

A tolerância de vinte segundos é uma escolha da bancada. O nome `Arquivo.Access` identifica localmente o tipo da identidade criada pelo manipulador. A exigência de `typ` com valor `Bearer` no corpo é específica do perfil do Keycloak que vamos usar. Não confunda esse campo com o cabeçalho criptográfico. O escopo é uma lista de palavras separadas por espaços. Procuramos a palavra inteira.

## Ligue uma identidade externa à ficha certa

**Em `src/Arquivo/Permissions.cs`, substitua**

```csharp
    };

    public static Actor? From(ClaimsPrincipal user) =>
        Lookup(user.FindFirstValue(ClaimTypes.NameIdentifier));
}
```

**Por**

```csharp
    };

    public static Actor? From(ClaimsPrincipal user)
    {
        if (user.Identity?.AuthenticationType == Microsoft.AspNetCore.Identity.IdentityConstants.ApplicationScheme)
            return Lookup(user.FindFirstValue(ClaimTypes.NameIdentifier));
        if (user.Identity?.AuthenticationType != "Arquivo.Access") return null;
        if (user.FindFirstValue("iss") != Tokens.Issuer) return null;
        return user.FindFirstValue("azp") switch
        {
            "relatorio" => new("bot", "azul", false),
            "balcao" => Lookup(user.FindFirstValue("sub") switch
            {
                "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1" => "ana",
                "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa2" => "leo",
                "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa3" => "rui",
                "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa4" => "bia",
                _ => null
            }),
            _ => null
        };
    }
}
```

**Em `src/Arquivo/Permissions.cs`, substitua**

```csharp
        var granted = need.Name switch
        {
            "read" or "edit" => controls || who.Id == paper.Guest,
            "export" or "share" => controls,
```

**Por**

```csharp
        var granted = need.Name switch
        {
            "read" when who.Id == "bot" => true,
            "read" or "edit" => controls || who.Id == paper.Guest,
            "export" or "share" => controls,
```

Os identificadores longos antecipam as quatro fichas fictícias do provedor local. Para uma pessoa, vinculamos emissor e sujeito, `iss` e `sub`. O cliente autorizado aparece como `azp` no perfil que testamos. O cliente `relatorio` será exclusivo para serviço. A função dessa identidade é ler os documentos da organização azul. Se o cadastro do cliente passasse a aceitar login humano, precisaríamos rever essa suposição. Nunca associe contas só por coincidência do nome exibido.

## Duas entradas para uma decisão de negócio

**Em `src/Arquivo/Changes.cs`, substitua**

```csharp
public static class Changes
{
    public static void MapChanges(this RouteGroupBuilder group)
    {
        var edits = group.MapGroup("/{id:int}").AddEndpointFilter(Accounts.Check);
        edits.MapPost("/titulo", (int id, Rename input, ClaimsPrincipal user, Registry db,
            IAuthorizationService auth, CancellationToken ct) =>
```

**Por**

```csharp
public static class Changes
{
    public static void MapChanges(this RouteGroupBuilder group, bool bearer)
    {
        var edits = group.MapGroup("/{id:int}");
        if (bearer) edits.RequireAuthorization("writer");
        else edits.AddEndpointFilter(Accounts.Check);
        edits.MapPost("/titulo", (int id, Rename input, ClaimsPrincipal user, Registry db,
            IAuthorizationService auth, CancellationToken ct) =>
```

**Em `src/Arquivo/Cabinet.cs`, substitua**

```csharp
    }

    public static void MapPapers(this RouteGroupBuilder group)
    {
        group.MapChanges();
        group.MapGet("/{id:int}", async Task<IResult> (int id, ClaimsPrincipal user,
            Registry db, IAuthorizationService auth, CancellationToken ct) =>
```

**Por**

```csharp
    }

    public static void MapPapers(this RouteGroupBuilder group, bool bearer = false)
    {
        group.MapChanges(bearer);
        group.MapGet("/{id:int}", async Task<IResult> (int id, ClaimsPrincipal user,
            Registry db, IAuthorizationService auth, CancellationToken ct) =>
```

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddAccounts();
builder.Services.AddCors(options => options.AddPolicy("panel", policy =>
    policy.WithOrigins("https://painel.arquivo.test")
```

**Por**

```csharp
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddAccounts();
builder.Services.AddAccessTokens();
builder.Services.AddCors(options => options.AddPolicy("panel", policy =>
    policy.WithOrigins("https://painel.arquivo.test")
```

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
    ctx.Response.Headers.CacheControl = "no-store";
    if (!ctx.Request.IsHttps && (ctx.Request.Path.StartsWithSegments("/conta") ||
        ctx.Request.Path == "/csrf" || ctx.Request.Path.StartsWithSegments("/documentos")))
    {
```

**Por**

```csharp
    ctx.Response.Headers.CacheControl = "no-store";
    if (!ctx.Request.IsHttps && (ctx.Request.Path.StartsWithSegments("/conta") ||
        ctx.Request.Path.StartsWithSegments("/api") ||
        ctx.Request.Path == "/csrf" || ctx.Request.Path.StartsWithSegments("/documentos")))
    {
```

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
app.MapAccounts();
app.MapGroup("/documentos").MapPapers();
app.Run();
```

**Por**

```csharp
app.MapAccounts();
app.MapGroup("/documentos").MapPapers();
app.MapGroup("/api/documentos").RequireAuthorization("reader").MapPapers(bearer: true);
app.Run();
```

O grupo externo exige a política de leitura. A escrita acrescenta a de edição, portanto requer ambos os escopos. Nessa entrada o cliente inclui explicitamente `Authorization`. O cookie da mesa não é aceito pelo esquema exigido. Só por isso podemos dispensar o filtro de cookie nessa rota. Se optássemos por transportar tokens em cookies, precisaríamos reavaliar a proteção.

## Exercício · Uma pessoa com acesso, um pedido sem credencial adequada

**Arquivo `tests/Checks/SchemeTests.cs`**

```csharp
using System.Net;
using Xunit;

public class SchemeTests
{
    [Fact]
    public async Task CookieDaMesaNaoAbreAPIExterna()
    {
        await using var lab = new Lab();
        using var http = lab.Browser();
        var ct = TestContext.Current.CancellationToken;
        using var login = await http.Post("/conta/entrar", await lab.Invite("ana"));
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        using var local = await http.GetAsync("/documentos/1", ct);
        Assert.Equal(HttpStatusCode.OK, local.StatusCode);
        using var api = await http.GetAsync("/api/documentos/1", ct);
        Assert.Equal(HttpStatusCode.Unauthorized, api.StatusCode);
        Assert.Contains(api.Headers.WwwAuthenticate, h => h.Scheme == "Bearer");
    }
}
```

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class SchemeTests --minimum-expected-tests 1
./m only SchemeTests
./m test
```

Por que o documento 1 produz 200 e depois 401 com a mesma pessoa no mesmo cliente? Que conclusão ainda falta?

**Resposta comentada.** A primeira chamada usa o cookie válido de Ana. A segunda exige Bearer e envia o desafio daquele esquema. As dezessete provas ainda não demonstram aceitação de um token correto. Para isso precisamos de um emissor e das chaves que ele realmente usa.

## Uma pessoa e dois pedidos

Ana já entrou pelo navegador. Agora um programa usa uma rota destinada a clientes externos. Qual pergunta vem antes de consultar a pasta da escola?

**Resposta comentada.** Verifique qual forma de identificação aquela rota aceita. Só depois de reconhecer a credencial apropriada faz sentido ligar a pessoa a uma organização e decidir o que ela pode fazer com a ata. Registre separadamente em qual dessas verificações o pedido parou.

**A seguir** · [Quem assina o relatório da madrugada](10%20-%20Quem%20assina%20o%20relat%C3%B3rio%20da%20madrugada.md)
