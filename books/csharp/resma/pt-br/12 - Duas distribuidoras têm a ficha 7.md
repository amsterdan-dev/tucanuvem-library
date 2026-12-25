# 12. Duas distribuidoras têm a ficha 7

Clara vende na Aurora. Davi também. Nara lê, sem poder editar. Bia vende na Maré. Desenhe duas gavetas e coloque uma ficha 7 em cada uma. Quando Bia pede `/orcamentos/7`, o caminho inteiro coincide com o de Clara. Que informação falta?

## Quem entrou e o que pode fazer agora

O navegador recebe um cookie protegido depois da entrada. A cada operação vamos usar o identificador dele para reler a conta no banco. Empresa e papel vêm desse vínculo atual. A edição de estudo permite escolher uma identidade fictícia em Development. Essa facilidade exige uma bancada privada. Desde já vamos implementar também o caminho de senha para a entrega.

**Em `src/Resma.Web/Resma.Web.csproj`, substitua**

```xml
  </ItemGroup>
```

**Por**

```xml
    <PackageReference Include="Microsoft.AspNetCore.Identity.EntityFrameworkCore" Version="10.0.16" />
  </ItemGroup>
```

**Em `src/Resma.Web/Dados/ResmaDb.cs`, substitua**

```csharp
public class ResmaDb(DbContextOptions<ResmaDb> opcoes) : DbContext(opcoes)
```

**Por**

```csharp
public class ResmaDb(DbContextOptions<ResmaDb> opcoes)
    : Microsoft.AspNetCore.Identity.EntityFrameworkCore.IdentityDbContext<Usuario>(opcoes)
```

**Em `src/Resma.Web/Dados/ResmaDb.cs`, substitua**

```csharp
        b.Entity<Ficha>().HasKey(f => new { f.Empresa, f.Id });
```

**Por**

```csharp
        base.OnModelCreating(b);
        b.Entity<Ficha>().HasKey(f => new { f.Empresa, f.Id });
```

**Arquivo `src/Resma.Web/Acesso/Sessao.cs`**

```csharp
global using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Antiforgery;

public class Usuario : IdentityUser
{
    public required string Empresa { get; set; }
    public bool Vende { get; set; }
}

public class Sessao
{
    public Usuario Pessoa { get; set; } = null!;
    public string Empresa => Pessoa.Empresa;
    public string Contexto => Pessoa.Id + "/" + Uri.EscapeDataString(Empresa);

    public static async Task Preparar(IServiceProvider servicos, bool estudo)
    {
        using var escopo = servicos.CreateScope();
        var usuarios = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        foreach (var nome in new[] { "Clara", "Davi", "Nara", "Bia" })
        {
            if (await usuarios.FindByNameAsync(nome) != null) continue;
            var u = new Usuario { UserName = nome, Empresa = nome == "Bia" ? "Maré" : "Aurora",
                Vende = nome != "Nara" };
            var r = estudo ? await usuarios.CreateAsync(u) :
                await usuarios.CreateAsync(u, File.ReadAllText("/run/secrets/" + nome).Trim());
            if (!r.Succeeded) throw new InvalidOperationException("Confira a conta " + nome);
        }
    }

    public static async Task Proteger(HttpContext c, RequestDelegate proximo)
    {
        if (c.GetEndpoint() == null || c.Request.Path.Value?.ToLowerInvariant() is
            "/" or "/entrar" or "/turno" or "/saude/vida" or "/saude/pronta")
        {
            await proximo(c);
            return;
        }
        var s = c.RequestServices;
        var u = await s.GetRequiredService<UserManager<Usuario>>().GetUserAsync(c.User);
        if (u == null) { c.Response.StatusCode = 401; return; }
        var sessao = s.GetRequiredService<Sessao>();
        sessao.Pessoa = u;
        if (c.Request.Headers.TryGetValue("X-Resma-Contexto", out var contexto) &&
            contexto.ToString() != sessao.Contexto)
        { c.Response.StatusCode = 409; return; }
        if (!HttpMethods.IsGet(c.Request.Method))
        {
            if (!u.Vende) { c.Response.StatusCode = 403; return; }
            if (!await s.GetRequiredService<IAntiforgery>().IsRequestValidAsync(c))
            { c.Response.StatusCode = 400; return; }
        }
        await proximo(c);
    }
}
```

`Scoped` vai criar uma sessão por requisição. Um singleton aqui deixaria Bia sobrescrever a empresa de Clara. Autenticação responde quem chegou, autorização decide se pode escrever, e a verificação antifalsificação exige o par de cookie e token do formulário. Uma página de outra origem não deveria conseguir fabricar a operação apenas aproveitando o cookie.

**Arquivo `src/Resma.Web/Pages/Entrar.cshtml`**

```cshtml
@page
@model EntrarModel
<!doctype html>
<html lang="pt-BR"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Resma · Entrar</title>
<main><h1>Resma</h1>
<form method="post">
<label>Nome <input name="nome" autocomplete="username" required></label>
<label>Senha <input name="senha" type="password" autocomplete="current-password"></label>
<button>Entrar</button>
</form>
<p>@Model.Aviso</p>
</main></html>
```

**Arquivo `src/Resma.Web/Pages/Entrar.cshtml.cs`**

```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class EntrarModel(SignInManager<Usuario> login, IWebHostEnvironment ambiente) : PageModel
{
    public string Aviso => ambiente.IsDevelopment() ? "Bancada local. Use o nome de estudo." : "";
    public async Task<IActionResult> OnPostAsync(string nome, string? senha)
    {
        if (string.IsNullOrWhiteSpace(nome)) return BadRequest();
        if (ambiente.IsDevelopment())
        {
            var u = await login.UserManager.FindByNameAsync(nome);
            if (u == null) return Unauthorized();
            await login.SignInAsync(u, false);
        }
        else if (!(await login.PasswordSignInAsync(nome, senha ?? "", false, true)).Succeeded)
            return Unauthorized();
        return Redirect("/mesa");
    }
}
```

## Fechar o caminho antigo

Substitua o ponto de entrada por inteiro. Repare na ordem. Roteamento identifica o destino, autenticação lê o cookie e o filtro confere a permissão antes de qualquer acesso ao modelo. As páginas mantêm a proteção automática do Razor, inclusive em Entrar.

**Reescreva `src/Resma.Web/Program.cs` por inteiro**

```csharp
using Microsoft.Extensions.AI;
using OllamaSharp;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IChatClient>(_ =>
    new OllamaApiClient(new Uri("http://modelo:11434"), "qwen3:0.6b"));
builder.Services.AddTransient<LeitorDeMensagem>();
builder.Services.AddRazorPages();
var conexao = builder.Configuration.GetConnectionString("Banco") ??
    "Host=db;Database=resma;Username=mesa;Password=estudo-mesa";
builder.Services.AddDbContext<ResmaDb>(o => o.UseNpgsql(conexao));
builder.Services.AddIdentity<Usuario, IdentityRole>().AddEntityFrameworkStores<ResmaDb>();
builder.Services.AddScoped<Sessao>();
builder.Services.AddAntiforgery(o => o.HeaderName = "X-CSRF");
var app = builder.Build();
if (args.Contains("contas"))
{
    await Sessao.Preparar(app.Services, app.Environment.IsDevelopment());
    return;
}
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.Use(Sessao.Proteger);
app.UseAuthorization();
app.MapRazorPages();
app.MapGet("/", () => Results.Redirect("/entrar"));
app.MapGet("/turno", () => "Mesa aberta · 01");
app.MapGet("/sessao", (HttpContext c, Microsoft.AspNetCore.Antiforgery.IAntiforgery a, Sessao s)
    => new { s.Empresa, s.Pessoa.Vende, token = a.GetAndStoreTokens(c).RequestToken });
Api.Mapear(app);
app.Run();
public partial class Program { }
```

**Arquivo `src/Resma.Web/Dados/Api.cs`**

```csharp
public static class Api
{
    public static void Mapear(WebApplication app)
    {
        app.MapPost("/orcamentos", async (ResmaDb db, Sessao s, Pedido p, int numero) =>
        {
            if (numero < 1) return Results.BadRequest();
            if (await db.Fichas.FindAsync(s.Empresa, numero) != null) return Results.Conflict();
            var f = Ficha.Nova(s.Empresa, numero, p);
            db.Add(f);
            await db.SaveChangesAsync();
            return Results.Created("/orcamentos/" + numero, f);
        });
        app.MapGet("/orcamentos/{id:int}", async (int id, ResmaDb db, Sessao s) =>
            await db.Fichas.FindAsync(s.Empresa, id) is { } f ? Results.Ok(f) : Results.NotFound());
        app.MapPost("/orcamentos/{id:int}/sugestoes", async (int id, ResmaDb db,
            Sessao s, LeitorDeMensagem leitor, CancellationToken ct) =>
        {
            var f = await db.Fichas.FindAsync(s.Empresa, id);
            if (f == null) return Results.NotFound();
            return Results.Ok(await leitor.Extrair(string.Join("\n", f.Ler().Mensagens), ct));
        });
    }
}
```

Retire o atalho avulso. O formulário antigo continua calculando manualmente. Vamos reaproveitar o arquivo de navegador como cliente da nova API. Desative a sugestão avulsa retirando o botão e o método da página.

**Em `src/Resma.Web/Pages/Mesa.cshtml`, substitua**

```cshtml
<button>Calcular</button>
<button asp-page-handler="Sugerir" formnovalidate>Sugerir</button>
```

**Por**

```cshtml
<button>Calcular</button>
```

**Em `src/Resma.Web/Pages/Mesa.cshtml.cs`, substitua**

```csharp
    public async Task OnPostSugerirAsync([FromServices] LeitorDeMensagem leitor)
    {
        if (Texto is not { Length: > 0 and <= 4000 }) { Aviso = "Revise a mensagem."; return; }
        try { Aviso = await leitor.Ler(Texto, HttpContext.RequestAborted); }
        catch (HttpRequestException) { Aviso = "Modelo indisponível. Continue à mão."; }
    }

    public void OnPost()
```

**Por**

```csharp
    public void OnPost()
```

**Reescreva `src/Resma.Web/wwwroot/mesa.js` por inteiro**

```javascript
async function api(url, metodo = "GET", dados, revisao) {
  const sessao = await fetch("/sessao")
  if (!sessao.ok) throw new Error("Entre novamente.")
  const {token} = await sessao.json()
  const headers = {"X-CSRF": token, "Content-Type": "application/json"}
  if (revisao != null) headers["If-Match"] = '"' + revisao + '"'
  return fetch(url, {method: metodo, headers, body: JSON.stringify(dados)})
}
```

O campo de contexto é uma conferência opcional da aba. Mais adiante, o navegador enviará a identidade da página que a pessoa está vendo. Se a sessão mudou em outra aba, um 409 impede misturar atendimentos. Quem determina a empresa continua sendo o usuário consultado pelo servidor. A ausência desse cabeçalho não concede nenhuma permissão.

## Prova de duas janelas

```bash
./m banco
./m dotnet restore src/Resma.Web
./m dotnet ef migrations add Contas --project src/Resma.Web
./m dotnet ef migrations script Inicial Contas --project src/Resma.Web
./m migrar
./m dotnet run --project src/Resma.Web -- contas
./m web
```

Entre em [Resma](http://127.0.0.1:5080/) como Clara, sem senha. Em outra sessão privada entre como Bia. Na página Mesa, abra o console do navegador. Leia e digite **uma expressão por vez**. Espere o resultado de cada linha antes de digitar a próxima. Se você juntar as três, o JavaScript pode interpretar o parêntese inicial como uma chamada ao resultado anterior. Não copie nem mostre cookies ou tokens. Com Bia, crie a ficha da Maré.

```javascript
(await api("/orcamentos/7")).status
(await api("/orcamentos?numero=7","POST",{comprador:"Sol",mensagens:["Só na Maré"],itens:[]})).status
(await (await api("/orcamentos/7")).json()).empresa
```

Espere 404, 201, Maré. Se o console avisar que `status` não é uma função, consulte a ficha antes de repetir a criação. O segundo pedido pode já ter sido gravado. Na sessão de Clara, repita só a leitura final e espere Aurora. Faça um POST sem token com `(await fetch("/orcamentos/7/sugestoes",{method:"POST"})).status`. Espere 400. Entre por `/entrar` como Nara. `(await api("/orcamentos/7/sugestoes","POST")).status` deve dar 403 mesmo sem o modelo disponível. `(await api("/sugestoes","POST",[])).status` deve dar 404. Se a primeira leitura de Bia mostrou Aurora, pare e confira a chave composta e a consulta antes de qualquer gravação.

**Uma revogação ao vivo.** Se o papel de Clara mudar com a tela aberta, por que a próxima gravação já deve falhar? A leitura de `Usuario` ocorre no servidor a cada requisição. O cookie ainda identifica a pessoa. Confiar no botão visível deixaria uma janela de escrita indevida.

[Sumário](Sum%C3%A1rio.md) · [O preço que vale para esta escola](13%20-%20O%20pre%C3%A7o%20que%20vale%20para%20esta%20escola.md)
