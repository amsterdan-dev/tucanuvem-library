# 2. A primeira sessão de Ana

Ana aceitou o convite da escola. Ainda não confirmou o endereço de e-mail. Uma pessoa que conhece a senha consegue iniciar uma sessão? E se um site tentar enviar o formulário de entrada sem a participação do nosso cliente?

Vamos testar a entrada de uma pessoa convidada. O responsável pelo cadastro cria a conta por um canal interno. Ninguém escolhe uma organização ao criar uma conta pública. Vamos simular a entrega do convite dentro da prova e usar os serviços reais do Identity para o resto.

## Guarde contas e documentos no laboratório

**Em `src/Arquivo/Arquivo.csproj`, substitua**

```xml
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

**Por**

```xml
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Identity.EntityFrameworkCore" Version="10.0.16" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.16" />
  </ItemGroup>
</Project>
```

A primeira biblioteca integra o Identity ao EF Core. A segunda usa SQLite para manter a bancada pequena e permitir transações reais. Defina logo o esquema que as etapas seguintes vão usar. `Member` herda as propriedades de identidade. `Paper` pertence à aplicação. O dono é um identificador estável e o convidado pode estar ausente. Voltaremos à revisão quando duas gravações disputarem o mesmo documento.

**Arquivo `src/Arquivo/Registry.cs`**

```csharp
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public sealed class Member : IdentityUser;

public sealed class Paper
{
    public int Id { get; set; }
    public required string Org { get; set; }
    public required string Owner { get; set; }
    public required string Title { get; set; }
    public string? Guest { get; set; }
    public int Revision { get; set; }
}

public sealed class Registry(DbContextOptions<Registry> options) : IdentityDbContext<Member>(options)
{
    public DbSet<Paper> Papers => Set<Paper>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<Paper>().Property(p => p.Revision).IsConcurrencyToken();
    }
}
```

O mapeamento da classe base prepara as tabelas do Identity. O token de concorrência faz o EF incluir a revisão original na condição de escrita. Os testes criarão uma base por aplicação. `EnsureCreated` basta para montar uma base nova com esse esquema fixo. Não atualiza uma base antiga se você mudar colunas. Em uma aplicação com dados reais, planeje e teste migrações.

## Acompanhe três pedidos

1. O cliente solicita `/csrf`. Recebe um cookie e um valor para mandar no cabeçalho das próximas operações.
2. Apresenta o par na entrada junto das credenciais. O servidor confere a senha, a confirmação de e-mail e a situação da conta. Com sucesso, envia o cookie de sessão.
3. Já identificado, o cliente pede um novo par para sair. O token de requisição pode estar associado à identidade. Reutilizar o valor do visitante anônimo depois da entrada mistura contextos.

**Arquivo `src/Arquivo/Accounts.cs`**

```csharp
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

public record Login(string User, string Password);

public static class Accounts
{
    public static void AddAccounts(this IServiceCollection services)
    {
        services.AddDbContext<Registry>((sp, options) =>
        {
            var dir = sp.GetRequiredService<IConfiguration>()["DataDir"] ?? "/state/student/data";
            Directory.CreateDirectory(dir);
            options.UseSqlite(new SqliteConnectionStringBuilder
            {
                DataSource = Path.Combine(dir, "registry.db"), Pooling = false
            }.ToString());
        });
        services.AddIdentity<Member, IdentityRole>(o =>
        {
            o.User.RequireUniqueEmail = true;
            o.SignIn.RequireConfirmedEmail = true;
            o.Password.RequiredLength = 15;
            o.Lockout.MaxFailedAccessAttempts = 5;
        }).AddEntityFrameworkStores<Registry>().AddDefaultTokenProviders();
        services.AddAntiforgery(o =>
        {
            o.HeaderName = "X-CSRF";
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
    }

    public static async ValueTask<object?> Check(EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var csrf = http.RequestServices.GetRequiredService<IAntiforgery>();
        if (!await csrf.IsRequestValidAsync(http)) return Results.BadRequest();
        return await next(context);
    }

    public static void MapAccounts(this WebApplication app)
    {
        app.MapGet("/csrf", (HttpContext http, IAntiforgery csrf) =>
            Results.Ok(new { token = csrf.GetAndStoreTokens(http).RequestToken })).AllowAnonymous();

        var account = app.MapGroup("/conta")
            .AddEndpointFilter(Check);
        account.MapPost("/entrar", async (Login login, SignInManager<Member> sign) =>
        {
            var result = await sign.PasswordSignInAsync(login.User, login.Password,
                isPersistent: false, lockoutOnFailure: true);
            return result.Succeeded ? Results.NoContent() : Results.Unauthorized();
        }).AllowAnonymous();
        account.MapPost("/sair", async (SignInManager<Member> sign) =>
        {
            await sign.SignOutAsync();
            return Results.NoContent();
        });
    }
}
```

O [ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0) cuida do armazenamento da senha e da emissão do tíquete. `lockoutOnFailure` faz uma tentativa incorreta contar para o bloqueio. A duração de uma sessão e o bloqueio de uma conta resolvem problemas diferentes.

O filtro interrompe um pedido sem a prova [antifalsificação](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0). Um navegador pode anexar cookies automaticamente. O valor lido pelo cliente da aplicação e devolvido em `X-CSRF` acrescenta uma exigência que um formulário de outro site não satisfaz por si só. O `AllowAnonymous` da entrada dispensa uma sessão anterior, mantendo o filtro.

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddCookie(IdentityConstants.ApplicationScheme);
builder.Services.ConfigureApplicationCookie(o =>
{
```

**Por**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddAccounts();
builder.Services.ConfigureApplicationCookie(o =>
{
```

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
var app = builder.Build();
app.Use(async (ctx, next) =>
{
```

**Por**

```csharp
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<Registry>();
    db.Database.EnsureCreated();
}
app.Use(async (ctx, next) =>
{
```

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
app.MapGet("/pronto", () => Results.Ok(new { service = "arquivo" })).AllowAnonymous();
app.MapGet("/eu", () => Results.Ok(new { authenticated = true }));
app.Run();
```

**Por**

```csharp
app.MapGet("/pronto", () => Results.Ok(new { service = "arquivo" })).AllowAnonymous();
app.MapGet("/eu", () => Results.Ok(new { authenticated = true }));
app.MapAccounts();
app.Run();
```

O Identity registra o esquema que antes montamos à mão. Se deixássemos os dois registros, a aplicação tentaria adicionar o mesmo esquema duas vezes. Mantemos as opções do cookie e reduzimos a verbosidade dos logs da bancada.

## Faça o convite atravessar o serviço real

**Arquivo `tests/Checks/Lab.cs`**

```csharp
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class Lab : WebApplicationFactory<Program>
{
    private readonly string dir = Directory.CreateTempSubdirectory().FullName;
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("DataDir", dir);

    public HttpClient Browser() => CreateClient(new()
    {
        BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
    });

    public static string Secret() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24)) + "aA8!";

    public async Task<Login> Invite(string id, bool confirm = true)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Member>>();
        var member = new Member { Id = id, UserName = id, Email = id + "@example.invalid" };
        var password = Secret();
        Assert.True((await users.CreateAsync(member, password)).Succeeded);
        if (confirm)
        {
            var code = await users.GenerateEmailConfirmationTokenAsync(member);
            Assert.True((await users.ConfirmEmailAsync(member, code)).Succeeded);
        }
        return new Login(id, password);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        Directory.Delete(dir, true);
    }
}

public static class BrowserActions
{
    public static async Task<HttpResponseMessage> Post(this HttpClient http, string path, object body)
    {
        var ct = TestContext.Current.CancellationToken;
        var token = await http.GetFromJsonAsync<Dictionary<string, string>>("/csrf", ct);
        using var req = new HttpRequestMessage(HttpMethod.Post, path);
        req.Headers.Add("X-CSRF", token!["token"]);
        req.Content = JsonContent.Create(body);
        return await http.SendAsync(req, ct);
    }
}
```

A fábrica troca apenas o diretório de dados e o endereço de teste. A senha aleatória existe durante a prova. `GenerateEmailConfirmationTokenAsync` e `ConfirmEmailAsync` simulam as duas pontas do convite. O teste não verifica a entrega de e-mail. A chamada `Post` busca a proteção de cada operação com o mesmo cliente, que conserva os cookies.

**Em `tests/Checks/BoundaryTests.cs`, substitua**

```csharp
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
```

**Por**

```csharp
using Xunit;
```

**Em `tests/Checks/BoundaryTests.cs`, substitua**

```csharp
    public async Task PortaDeEntrada(string path, int status)
    {
        await using var app = new WebApplicationFactory<Program>();
        using var http = app.CreateClient(new()
        {
```

**Por**

```csharp
    public async Task PortaDeEntrada(string path, int status)
    {
        await using var app = new Lab();
        using var http = app.CreateClient(new()
        {
```

**Arquivo `tests/Checks/SessionTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using Xunit;

public class SessionTests
{
    [Fact]
    public async Task EntradaESaida()
    {
        await using var lab = new Lab();
        var user = await lab.Invite("ana");
        using var http = lab.Browser();
        var ct = TestContext.Current.CancellationToken;
        using var start = await http.Post("/conta/entrar", user);
        Assert.Equal(HttpStatusCode.NoContent, start.StatusCode);
        var cookie = start.Headers.GetValues("Set-Cookie").Single(
            s => s.StartsWith("__Host-Arquivo="));
        foreach (var flag in new[] { "secure", "httponly", "samesite=strict" })
            Assert.True(cookie.Contains(flag, StringComparison.OrdinalIgnoreCase));
        using var before = await http.GetAsync("/eu", ct);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        using var end = await http.Post("/conta/sair", new {});
        Assert.Equal(HttpStatusCode.NoContent, end.StatusCode);
        using var after = await http.GetAsync("/eu", ct);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task ExigeConfirmacaoESinalDoCliente()
    {
        await using var lab = new Lab();
        var pending = await lab.Invite("ana", false);
        using var http = lab.Browser();
        using var missing = await http.PostAsJsonAsync("/conta/entrar", pending,
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        using var denied = await http.Post("/conta/entrar", pending);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
    }
}
```

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class SessionTests --minimum-expected-tests 2
./m only SessionTests
./m test
```

Espere quatro casos no total. Observe a diferença entre 400 sem o par de proteção e 401 com o par válido e uma conta ainda pendente. No navegador simulado, `/eu` passa de 200 para 401 depois da saída. O teste em memória não comprova negociação TLS. Faremos uma prova de rede mais adiante.

## Exercício · Uma senha correta pode falhar

Altere em uma cópia o convite do segundo teste para confirmar a conta. Antes de executar, escolha qual asserção deve falhar. Restaure a chamada original depois de observar a resposta.

**Resposta comentada.** O primeiro pedido ainda carece de proteção e recebe 400. O segundo agora consegue entrar e devolve 204. Se ambos passassem, alguma outra barreira estaria escondendo a decisão que queríamos observar. E se alguém copiou um tíquete antes de sair? A exclusão do cookie neste cliente não prova a invalidação de todas as cópias. Guardaremos essa pergunta para a recuperação da conta.

**A seguir** · [Administradora de qual organização](03%20-%20Administradora%20de%20qual%20organiza%C3%A7%C3%A3o.md)
