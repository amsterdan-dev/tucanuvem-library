# 12. Quem pode confirmar a entrega

Bia consegue conferir a instrução do portão azul. Ela troca o último número do endereço e vê a portaria de Caio. A equipe tinha testado o login. Qual linha da tabela teria impedido esse incidente?

| Identidade | Recurso | Leitura | Confirmação |
| --- | --- | --- | --- |
| Ausente ou cookie inválido | 1 | 401 | 401 |
| Bia | 1 | 200 | 204 |
| Bia | 2 ou 99 inexistente | 404 | 404 |
| Caio | 1 | 404 | 404 |
| Caio | 2 | 200 | 204 |

São duas decisões. A primeira identifica a pessoa. A segunda usa **a pessoa e o recurso**. Aqui escolhemos esconder a existência de instruções alheias. Em um painel em que todos conhecem as entregas e apenas supervisores podem confirmar, `403` poderia comunicar melhor a decisão.

## Restrinja o grupo inteiro

**Arquivo `src/Shipping/Reviews.cs`**

```csharp
using System.Collections.Concurrent;

namespace Shipping;

public record Review(string Owner, string Note);

public sealed class ChecksLog
{
    public ConcurrentDictionary<int, Review> Items { get; } = new()
    {
        [1] = new("bia", "Portão azul"),
        [2] = new("caio", "Entregar na portaria")
    };
    public ConcurrentDictionary<int, string> Confirmed { get; } = new();
}

public static class Reviews
{
    public static void MapReviews(this WebApplication app)
    {
        var group = app.MapGroup("/conferencias/{id:int}")
            .RequireAuthorization()
            .DisableCookieRedirect();
        group.AddEndpointFilter(async (ctx, next) =>
        {
            var http = ctx.HttpContext;
            var log = http.RequestServices.GetRequiredService<ChecksLog>();
            var id = int.Parse((string)http.Request.RouteValues["id"]!);
            if (!log.Items.TryGetValue(id, out var review) ||
                review.Owner != http.User.Identity?.Name)
                return Results.NotFound();
            return await next(ctx);
        });

        group.MapGet("", (int id, ChecksLog log) => Results.Ok(new { log.Items[id].Note }));
        group.MapPut("", (int id, ChecksLog log, HttpContext http) =>
        {
            if (http.Request.Headers["X-Confirm"] != "yes") return Results.BadRequest();
            log.Confirmed[id] = http.User.Identity!.Name!;
            return Results.NoContent();
        });
    }
}
```

O grupo exige autenticação. O [filtro de endpoint](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/min-api-filters?view=aspnetcore-10.0) só encaminha a chamada se a instrução pertencer à pessoa autenticada. A leitura projeta apenas a nota. A escrita registra quem confirmou usando a identidade recebida do servidor. Um nome enviado em JSON pelo navegador não decide a autoria.

Mantemos os donos fixos em memória. Se pudessem mudar durante uma operação, precisaríamos conferir a permissão juntamente com a gravação. Ao compartilhar regras entre rotas, considere a [autorização por recurso do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resourcebased?view=aspnetcore-10.0).

**Em `src/Shipping/Program.cs`, substitua**

```csharp
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
var app = builder.Build();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
```

**Por**

```csharp
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddAuthentication("DeskCookie").AddCookie("DeskCookie", o =>
{
    o.Cookie.Name = "exp.operator";
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Strict;
});
builder.Services.AddAuthorization();
builder.Services.AddSingleton<ChecksLog>();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
var app = builder.Build();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.MapReviews();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
```

### Quem escolhe entre 302 e 401?

Uma página pode levar Bia à tela de login. O cliente que pede a instrução da caixa precisa saber que falta uma sessão válida. Se seguir o redirecionamento, pode receber `200` e o HTML da página de login. Por isso o teste desliga o redirecionamento automático e examina a primeira resposta.

O [ASP.NET Core 10 reconhece endpoints de API por metadados](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/api-endpoint-auth?view=aspnetcore-10.0). São informações que acompanham a rota quando o servidor a monta. O verbo PUT, sozinho, não anuncia uma API. Aqui o método pode devolver diferentes resultados pela interface `IResult` e dispensa um corpo JSON. Quando o servidor desafia o cliente a se autenticar, ainda nem chamou o método.

Na bancada com SDK 10.0.405, `DisableCookieRedirect()` torna a decisão explícita no grupo de conferências. Uma sessão ausente leva a `401`. A opção não muda outras rotas que possam vir a usar o mesmo esquema de [autenticação por cookie](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/cookie?view=aspnetcore-10.0). Interceptar o evento de login do esquema inteiro faria sentido se todas elas devessem seguir a mesma política. Já o `404` para uma pessoa autenticada na caixa errada continua sendo uma decisão do filtro.

### Um endereço no cabeçalho obriga o cliente a ir até lá?

Na primeira execução, um teste nosso exigiu que `Location` estivesse ausente. As duas linhas sem sessão válida falharam. Reveja o que o cliente de testes recebeu ao tentar abrir a caixa 1.

```http
HTTP/1.1 401 Unauthorized
Location: https://localhost/Account/Login?ReturnUrl=%2Fconferencias%2F1
```

Leia a primeira linha antes do endereço. O cliente recebeu um desafio de autenticação. Não houve resposta 302. Na [implementação de cookies desta versão](https://github.com/dotnet/aspnetcore/blob/v10.0.16/src/Security/Authentication/Cookies/src/CookieAuthenticationEvents.cs), o evento padrão ainda informa onde ficaria o login. `%2F` representa a barra do caminho de retorno. A bancada não oferece uma tela de login nesse endereço. Não envie o cookie automaticamente para um destino recebido.

Vamos verificar as duas coisas separadamente. Para as linhas que esperam 401, exigimos o endereço de login da própria bancada com o caminho solicitado codificado. Nas demais, exigimos ausência de `Location`. A leitura e a escrita usam a mesma regra de sessão e o mesmo caminho, então podemos reutilizar o destino esperado. Essa segunda asserção registra o comportamento do esquema atual. Se sua API prometer omitir o endereço, configure o evento `OnRedirectToLogin` para responder apenas com o status e teste a ausência explicitamente.

## Como entrar sem criar uma porta de testes na API

A fábrica dá ao **teste** acesso ao protetor de tíquetes do próprio servidor. O ensaio cria uma identidade, protege o tíquete e monta o cabeçalho. A aplicação precisa ler o cookie, verificar a proteção e aplicar a permissão. A cadeia começa depois de uma autenticação hipotética. Não há uma rota especial para fingir ser Bia.

**Arquivo `tests/Checks/AccessTests.cs`**

```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shipping;
using Xunit;

public class AccessTests
{
    [Theory]
    [InlineData(null, 1, 401, 401)]
    [InlineData("bia", 1, 200, 204)]
    [InlineData("bia", 2, 404, 404)]
    [InlineData("caio", 1, 404, 404)]
    [InlineData("caio", 2, 200, 204)]
    [InlineData("bia", 99, 404, 404)]
    [InlineData("corrompido", 1, 401, 401)]
    public async Task ConferenciaPrivada(string? name, int id, int read, int write)
    {
        await using var server = new WebApplicationFactory<Desk>();
        using var http = server.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        var log = server.Services.GetRequiredService<ChecksLog>();
        if (name != null)
        {
            var options = server.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
                .Get("DeskCookie");
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, name)], "DeskCookie");
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), "DeskCookie");
            var value = name == "corrompido" ? "invalid" : options.TicketDataFormat.Protect(ticket);
            http.DefaultRequestHeaders.Add("Cookie", $"exp.operator={value}");
        }
        var path = $"/conferencias/{id}";
        var ct = TestContext.Current.CancellationToken;
        using var view = await http.GetAsync(path, ct);
        var body = await view.Content.ReadAsStringAsync(ct);
        Assert.Equal(read, (int)view.StatusCode);
        Uri? destino = read == 401
            ? new Uri("https://localhost/Account/Login?ReturnUrl=" + Uri.EscapeDataString(path))
            : null;
        Assert.Equal(destino, view.Headers.Location);
        Assert.Empty(log.Confirmed);
        if (read == 200)
        {
            var json = System.Text.Json.Nodes.JsonNode.Parse(body)!.AsObject();
            Assert.Single(json);
            Assert.Equal(log.Items[id].Note, json["note"]!.GetValue<string>());
        }
        else
        {
            var error = System.Text.Json.Nodes.JsonNode.Parse(body)!.AsObject();
            Assert.False(error.ContainsKey("note"));
            foreach (var review in log.Items.Values)
                Assert.DoesNotContain(review.Note, error.ToJsonString(
                    new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        }

        if (read == 200)
        {
            using var missing = await http.PutAsync(path, null, ct);
            Assert.Equal(400, (int)missing.StatusCode);
            Assert.Empty(log.Confirmed);

            using var refusal = new HttpRequestMessage(HttpMethod.Put, path);
            refusal.Headers.Add("X-Confirm", "no");
            using var refused = await http.SendAsync(refusal, ct);
            Assert.Equal(400, (int)refused.StatusCode);
            Assert.Empty(log.Confirmed);
        }

        http.DefaultRequestHeaders.Add("X-Confirm", "yes");
        using var result = await http.PutAsync(path, null, ct);
        Assert.Equal(write, (int)result.StatusCode);
        Assert.Equal(destino, result.Headers.Location);
        if (write == 204)
        {
            var entry = Assert.Single(log.Confirmed);
            Assert.Equal(id, entry.Key);
            Assert.Equal(name, entry.Value);
        }
        else Assert.Empty(log.Confirmed);
    }
}
```

### Três tentativas da mesma pessoa

Siga Bia na caixa 1. Logo após o GET, a coleção precisa estar vazia. Ler uma instrução não confirma a entrega. O primeiro PUT omite a confirmação. O segundo traz `no` só naquela mensagem. Ambos devem receber `400` e deixar o registro vazio. Só em seguida o cliente passa a enviar `yes` e esperamos `204`. Se lêssemos o dicionário apenas no fim, uma confirmação prematura poderia ser sobrescrita pela correta, com a mesma chave e o mesmo nome.

Repita o raciocínio com Bia na caixa 2. Nesse caso enviamos `yes` diretamente. O pedido satisfaz a convenção do balcão, mas Bia continua sem acesso. Se o teste sempre omitisse a confirmação, seria mais difícil separar a recusa por falta de permissão de uma recusa por pedido incompleto.

Na recusa, examinamos o corpo de leitura e o registro de confirmações. A decodificação do JSON e a nova serialização no teste permitem procurar também o acento de `Portão` quando veio escapado. Esse texto serve só para comparação local. Cada linha ganha uma aplicação nova. Se uma autorização anterior preenchesse o dicionário, um teste de recusa poderia culpar a pessoa errada.

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class AccessTests --minimum-expected-tests 7
./m only AccessTests
./m test
./m contract
```

Espere sete linhas e 36 casos na suíte completa. O contrato do balcão público continua funcionando. Só o grupo de conferências está protegido. Este exercício não cobre a tela de login, a política de emissão de cookies, o navegador real ou uma análise completa de falsificação de requisições. O cabeçalho de confirmação é uma convenção do cliente de estudo.

**Provoque um desvio para o login.** Em uma cópia, acrescente `o.Events.OnRedirectToLogin = c => { c.Response.Redirect(c.RedirectUri); return Task.CompletedTask; };` dentro de `AddCookie`. Rode `./m only AccessTests`. O endereço continua plausível, mas as duas linhas sem sessão passam a receber 302 quando esperavam 401. Retire a alteração e exija sete linhas aprovadas antes da próxima experiência.

**Provoque uma confirmação prematura.** Na cópia descartável, remova em `Reviews.cs` apenas a linha que verifica `X-Confirm`. Rode `./m only AccessTests`. Nas duas linhas de titulares, procure `204` quando o teste esperava `400`. Restaure a linha e repita. Um erro de compilação ou um redirecionamento para login interromperia a prova antes da decisão que queremos medir.

## Exercício · O erro que um código de status esconde

Em uma cópia do projeto, abra chaves no ramo de recusa do `if` no filtro. Dentro delas coloque `log.Confirmed[id] = "intruso";` e, na linha seguinte, o `return Results.NotFound();` já existente. Deixe a chamada a `next` fora das chaves. Mantenha o status. Qual observação muda?

**Resposta comentada.** O `404` continua correto. `Assert.Empty` revela a gravação. Se o endpoint também disparasse uma mensagem, precisaríamos observar a fila ou a tabela de saída. Veremos uma fila real no próximo capítulo.

**A seguir** · [A mensagem que voltou para a fila](13%20-%20A%20mensagem%20que%20voltou%20para%20a%20fila.md)
