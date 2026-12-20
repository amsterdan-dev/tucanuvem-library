# 7. Três perguntas antes de gravar

O painel da escola vai sair de `api.arquivo.test` e ganhar o endereço `painel.arquivo.test`. O navegador passa a enxergar duas origens. O cliente continuará usando um cookie para conversar com a API. Basta permitir a origem para dispensar a proteção contra requisições forjadas?

Separe as perguntas. O navegador permite que o código desse site leia a resposta? A operação enviada com cookies traz a prova antifalsificação esperada? A pessoa tem direito de alterar aquele documento? São três verificações diferentes e uma aprovação não decide as demais.

## Uma origem por inteiro

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
```

**Por**

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
```

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddAccounts();
builder.Services.AddSingleton<IAuthorizationHandler, PaperHandler>();
builder.Services.ConfigureApplicationCookie(o =>
```

**Por**

```csharp
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddAccounts();
builder.Services.AddCors(options => options.AddPolicy("panel", policy =>
    policy.WithOrigins("https://painel.arquivo.test")
        .WithMethods("GET", "POST")
        .WithHeaders("Content-Type", "X-CSRF")
        .AllowCredentials()));
var protection = builder.Services.AddDataProtection().SetApplicationName("Arquivo.v1");
if (builder.Configuration["KeyDir"] is { } path)
    protection.PersistKeysToFileSystem(new DirectoryInfo(path));
builder.Services.AddSingleton<IAuthorizationHandler, PaperHandler>();
builder.Services.ConfigureApplicationCookie(o =>
```

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
{
    ctx.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseAuthentication();
app.UseAuthorization();
```

**Por**

```csharp
{
    ctx.Response.Headers.CacheControl = "no-store";
    if (!ctx.Request.IsHttps && (ctx.Request.Path.StartsWithSegments("/conta") ||
        ctx.Request.Path == "/csrf" || ctx.Request.Path.StartsWithSegments("/documentos")))
    {
        ctx.Response.StatusCode = 400;
        return;
    }
    await next();
});
app.UseRouting();
app.UseCors("panel");
app.UseAuthentication();
app.UseAuthorization();
```

Uma origem inclui esquema, nome do servidor e porta. Os dois endereços HTTPS do exemplo têm origens diferentes e pertencem ao mesmo site para as regras de `SameSite`. O painel precisaria solicitar o envio de credenciais, por exemplo com `credentials: "include"` em `fetch`. O cookie da API pertence ao host da API.

A regra [CORS do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/cors?view=aspnetcore-10.0) enumera a origem, os métodos e os cabeçalhos. O middleware roda depois do roteamento e antes da decisão de autorização. Assim pode responder à consulta preliminar `OPTIONS` sem exigir que o navegador autentique essa negociação.

O código também recusa o uso das rotas sensíveis de estudo por HTTP. Essa guarda age depois de o pedido chegar. Um cliente deve começar com HTTPS para proteger as credenciais em trânsito. Na próxima etapa vamos oferecer somente uma porta TLS dentro da rede de integração.

## Leia os cabeçalhos antes de comemorar o status

O painel pediu para usar `POST`, `Content-Type` e `X-CSRF`. Imagine que a resposta autorize a origem e só permita `GET`. Você daria a integração por concluída? Antes de abrir o teste, liste os cabeçalhos da resposta que precisam sustentar sua decisão.

O ensaio verifica a política configurada para este painel. Reunimos os valores separados por vírgulas e ordenamos os nomes para que uma troca de ordem não pareça mudança de política. A resposta aprovada precisa anunciar os métodos e cabeçalhos combinados. A [documentação de CORS no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/security/cors?view=aspnetcore-10.0) ajuda a interpretar o que o navegador verifica nessa negociação.

**Arquivo `tests/Checks/OriginTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class OriginTests
{
    [Theory]
    [InlineData("https://painel.arquivo.test", true)]
    [InlineData("https://outro.arquivo.test", false)]
    [InlineData("https://painel.arquivo.test:9443", false)]
    public async Task NegociacaoDeOrigem(string origin, bool approved)
    {
        await using var lab = new Lab();
        using var http = lab.Browser();
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/documentos/1/titulo");
        preflight.Headers.Add("Origin", origin);
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", "content-type,x-csrf");
        using var result = await http.SendAsync(preflight, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
        var allowed = result.Headers.TryGetValues("Access-Control-Allow-Origin", out var values);
        Assert.Equal(approved, allowed);
        if (approved)
        {
            Assert.Equal(origin, Assert.Single(values!));
            string[] Allowed(string name) => result.Headers.GetValues(name)
                .SelectMany(v => v.Split(',', StringSplitOptions.TrimEntries))
                .Select(v => v.ToLowerInvariant()).Order().ToArray();
            Assert.Equal(new[] { "get", "post" }, Allowed("Access-Control-Allow-Methods"));
            Assert.Equal(new[] { "content-type", "x-csrf" }, Allowed("Access-Control-Allow-Headers"));
            Assert.Equal("true", Assert.Single(
                result.Headers.GetValues("Access-Control-Allow-Credentials")));
        }
    }

    [Fact]
    public async Task OrigemPermitidaNaoSubstituiProtecaoDoPedido()
    {
        await using var lab = new Lab();
        using var http = lab.Browser();
        http.DefaultRequestHeaders.Add("Origin", "https://painel.arquivo.test");
        using var login = await http.Post("/conta/entrar", await lab.Invite("ana"));
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        var ct = TestContext.Current.CancellationToken;
        using var attempt = await http.PostAsJsonAsync("/documentos/1/titulo", new Rename("X"), ct);
        Assert.Equal(HttpStatusCode.BadRequest, attempt.StatusCode);
        using var scope = lab.Services.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<Registry>()
            .Papers.AsNoTracking().SingleAsync(p => p.Id == 1, ct);
        Assert.Equal("Ata da escola", stored.Title);
        Assert.Null(stored.Guest);
        Assert.Equal(0, stored.Revision);
    }
}
```

Envie mentalmente os três pedidos de negociação. Nesta configuração os três recebem 204. O que distingue a origem aprovada é o cabeçalho que o navegador procura. Mudar só a porta para 9443 basta para a resposta deixar de autorizar a origem. Clientes fora do navegador podem enviar requisições independentemente dessas regras.

O último caso traz sessão válida e origem aprovada. Ele omite o cabeçalho antifalsificação e precisa encontrar a ata intacta. Imagine que o servidor tenha incrementado a revisão antes da recusa. O título ainda seria “Ata da escola”, mas uma edição legítima poderia encontrar um conflito indevido. O teste abre outro escopo e confere a revisão zero, a ausência de convidado e o título completo. É uma prova do comportamento HTTP do servidor. O cliente em memória não aplica as regras de isolamento de um navegador.

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class OriginTests --minimum-expected-tests 4
./m only OriginTests
./m test
```

## Prepare a mudança de instância

Volte a `SetApplicationName` e `KeyDir`. A primeira opção define o nome usado no isolamento dos dados protegidos. A segunda, quando informada, indica onde guardar as chaves. O serviço de [Data Protection](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0) protege tíquetes e participa da proteção antifalsificação. Aplicações que precisam reconhecer os mesmos tíquetes devem combinar também esquema, formato e acesso às chaves.

## Exercício · Uma porta a mais

Adicione temporariamente a origem com a porta 9443 a `WithOrigins`. Rode apenas a classe de origem e restaure a configuração.

**Resposta comentada.** O terceiro caso passa a encontrar autorização para uma origem que o contrato ainda recusa. A falha chama atenção para uma ampliação de confiança. O comando sem filtro deve voltar a aprovar dezessete casos. Antes de autorizar uma origem nova, identifique quem controla o código executado ali.

**A seguir** · [O servidor que esqueceu Ana](08%20-%20O%20servidor%20que%20esqueceu%20Ana.md)
