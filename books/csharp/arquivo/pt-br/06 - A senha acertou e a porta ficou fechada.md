# 6. A senha acertou e a porta ficou fechada

A escola quer uma segunda prova para a conta de Ana. Ela digitou a senha certa e recebeu 202. Pode abrir a ata agora? A melhor forma de descobrir é interromper a jornada nesse instante e pedir `/eu`.

Vamos estudar o segundo fator com um aplicativo autenticador simulado. Usaremos TOTP, um código calculado a partir de uma chave compartilhada e de uma janela de tempo. O relógio do servidor e o do aplicativo precisam estar suficientemente próximos. Em uma máquina nova, confira a hora antes de culpar a pessoa.

## Desenhe o intervalo entre as duas provas

| Estado | Pedido | Resultado para Ana com fator ativo |
| --- | --- | --- |
| Visitante | Enviar senha correta | 202, etapa pendente |
| Etapa pendente | Consultar `/eu` | 401 |
| Etapa pendente | Enviar código inválido | 401 |
| Etapa pendente | Enviar código válido | 204 e sessão |
| Autenticada | Consultar `/eu` | 200 |

O Identity mantém o vínculo temporário entre o primeiro e o segundo passo. Por isso vamos usar o mesmo cliente para ambos. A confirmação recebe apenas o código. A pessoa que envia o segundo pedido não escolhe para qual conta quer concluir a entrada.

**Em `src/Arquivo/Accounts.cs`, substitua**

```csharp
using Microsoft.EntityFrameworkCore;

public record Login(string User, string Password);
```

**Por**

```csharp
using Microsoft.EntityFrameworkCore;

public record Factor(string Code);
public record Login(string User, string Password);
```

**Em `src/Arquivo/Accounts.cs`, substitua**

```csharp
        var account = app.MapGroup("/conta")
            .AddEndpointFilter(Check);
        account.MapPost("/entrar", async (Login login, SignInManager<Member> sign) =>
        {
            var result = await sign.PasswordSignInAsync(login.User, login.Password,
                isPersistent: false, lockoutOnFailure: true);
            return result.Succeeded ? Results.NoContent() : Results.Unauthorized();
        }).AllowAnonymous();
```

**Por**

```csharp
        var account = app.MapGroup("/conta")
            .AddEndpointFilter(Check);
        account.MapPost("/entrar", async Task<IResult> (Login login, SignInManager<Member> sign) =>
        {
            var result = await sign.PasswordSignInAsync(login.User, login.Password,
                isPersistent: false, lockoutOnFailure: true);
            if (result.RequiresTwoFactor) return Results.Accepted();
            return result.Succeeded ? Results.NoContent() : Results.Unauthorized();
        }).AllowAnonymous();
        account.MapPost("/fator", async (Factor input, SignInManager<Member> sign) =>
        {
            var result = await sign.TwoFactorAuthenticatorSignInAsync(input.Code,
                isPersistent: false, rememberClient: false);
            return result.Succeeded ? Results.NoContent() : Results.Unauthorized();
        }).AllowAnonymous();
```

`RequiresTwoFactor` representa uma continuação. A rota de fator ainda precisa permitir um cliente sem sessão completa. Ela conserva a verificação antifalsificação. `rememberClient: false` evita dispensar a segunda prova em uma futura entrada nesse cliente.

## Simule o autenticador fora do servidor

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
    <PackageReference Include="Otp.NET" Version="1.4.1" />
  </ItemGroup>
</Project>
```

[Otp.NET](https://github.com/kspearrin/Otp.NET) vai calcular os códigos no projeto de testes. A API continua usando o provedor do Identity. Para reproduzir o cadastro de um aparelho, a prova obtém uma chave nova e confirma o primeiro código antes de ativar a exigência.

**Arquivo `tests/Checks/FactorTests.cs`**

```csharp
using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OtpNet;
using Xunit;

public class FactorTests
{
    [Fact]
    public async Task SenhaSozinhaDeixaAEntradaPendente()
    {
        await using var lab = new Lab();
        var ana = await lab.Invite("ana");
        using var scope = lab.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Member>>();
        var member = (await users.FindByIdAsync("ana"))!;
        Assert.True((await users.ResetAuthenticatorKeyAsync(member)).Succeeded);
        var key = (await users.GetAuthenticatorKeyAsync(member))!;
        var app = new Totp(Base32Encoding.ToBytes(key));
        Assert.True(await users.VerifyTwoFactorTokenAsync(member,
            TokenOptions.DefaultAuthenticatorProvider, app.ComputeTotp()));
        Assert.True((await users.SetTwoFactorEnabledAsync(member, true)).Succeeded);

        using var browser = lab.Browser();
        using var first = await browser.Post("/conta/entrar", ana);
        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        var ct = TestContext.Current.CancellationToken;
        using var pending = await browser.GetAsync("/eu", ct);
        Assert.Equal(HttpStatusCode.Unauthorized, pending.StatusCode);
        using var invalid = await browser.Post("/conta/fator", new Factor("invalido"));
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);
        using var second = await browser.Post("/conta/fator", new Factor(app.ComputeTotp()));
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        using var allowed = await browser.GetAsync("/eu", ct);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }
}
```

Em uso real, o cadastro exige uma sessão apropriada e verificação adicional antes de trocar o aparelho. O material usado para montar um QR Code contém o segredo duradouro. Trate uma captura dele como credencial. Consulte o [fluxo de cadastro de autenticador](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-enable-qrcodes?view=aspnetcore-10.0). A bancada mantém essa etapa dentro do teste. Não existe uma rota pública para obter ou reiniciar a chave.

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class FactorTests --minimum-expected-tests 1
./m only FactorTests
./m test
```

O caso usa o relógio corrente. Duas leituras próximas podem produzir o mesmo código. A experiência confirma a exigência do fator depois da senha. Não mede a política de repetição dentro da janela nem cobre perda de aparelho ou recuperação de emergência.

## Exercício · Separe os navegadores

Mantenha o primeiro cliente depois da senha. Crie outro com `lab.Browser()` e tente concluir nele com um código válido antes de prosseguir no primeiro. O método `Post` buscará uma proteção antifalsificação própria para esse segundo cliente.

**Resposta comentada.** O segundo navegador não traz o vínculo temporário iniciado no primeiro e deve receber 401. Se entregarmos somente o código, falta identificar a jornada a que ele pertence. Refaça a prova com um só navegador e confira os treze casos. Por fim volte à pergunta de Bia. A exigência de mais um fator não modifica a organização de quem entra.

**A seguir** · [Três perguntas antes de gravar](07%20-%20Tr%C3%AAs%20perguntas%20antes%20de%20gravar.md)
