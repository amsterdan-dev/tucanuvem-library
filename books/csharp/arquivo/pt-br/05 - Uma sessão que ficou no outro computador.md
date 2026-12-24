# 5. Uma sessão que ficou no outro computador

Ana usou o computador da secretaria e foi embora sem sair. Em casa percebeu o erro. Redefiniu a senha e perguntou se o computador da escola ainda consegue ler a ata. Antes de responder, lembre o que o navegador apresenta a cada chamada.

Ele apresenta o tíquete emitido no login. O servidor pode reconhecer esse tíquete sem consultar de novo a senha. Para testar a consequência, vamos deixar o primeiro cliente aberto e recuperar a conta a partir do segundo.

## Separe o pedido de recuperação da entrega

**Arquivo `src/Arquivo/Recovery.cs`**

```csharp
using System.Collections.Concurrent;
using Microsoft.AspNetCore.Identity;

public record Ask(string User);
public record Reset(string User, string Code, string NewPassword);

public sealed class Mailbox
{
    private readonly ConcurrentDictionary<string, string> pending = new();
    public void Send(string address, string code) => pending[address] = code;
    public string Receive(string address) =>
        pending.TryRemove(address, out var code) ? code : throw new InvalidOperationException();
}

public static class Recovery
{
    public static void MapRecovery(this RouteGroupBuilder account)
    {
        account.MapPost("/recuperar", async (Ask input, UserManager<Member> users, Mailbox mail) =>
        {
            var member = await users.FindByNameAsync(input.User);
            if (member is { EmailConfirmed: true, Email: not null })
                mail.Send(member.Email, await users.GeneratePasswordResetTokenAsync(member));
            return Results.Accepted();
        }).AllowAnonymous();

        account.MapPost("/redefinir", async Task<IResult> (Reset input, UserManager<Member> users) =>
        {
            var member = await users.FindByNameAsync(input.User);
            if (member == null || !member.EmailConfirmed) return Results.BadRequest();
            var result = await users.ResetPasswordAsync(member, input.Code, input.NewPassword);
            return result.Succeeded ? Results.NoContent() : Results.BadRequest();
        }).AllowAnonymous();
    }
}
```

A resposta de recuperação é 202 tanto para uma conta confirmada quanto para um nome desconhecido. O endereço de destino vem do cadastro. Quem iniciou o pedido não pode substituí-lo por um endereço próprio. Um nome de conta conhecido não basta para obter o código. A caixa de correio só é acessível diretamente pelo teste.

A simulação guarda o último código em memória. Ela perde os dados ao reiniciar e não compartilha mensagens entre servidores. Em produção, a [recuperação de conta](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/accconfirm?view=aspnetcore-10.0) exige um canal de entrega confiável. Avalie limitação de solicitações, diferenças de tempo de resposta, abuso contra destinatários e proteção do link nos registros de acesso. Respostas iguais por si só não resolvem todos esses riscos.

## Escolha quanto tempo aceitar uma sessão antiga

O Identity mantém um marcador de segurança, o *security stamp*. Mudanças de credenciais podem invalidar o valor no tíquete anterior. O custo de perceber essa alteração depende da frequência com que o servidor consulta o cadastro.

**Em `src/Arquivo/Accounts.cs`, substitua**

```csharp
            o.Lockout.MaxFailedAccessAttempts = 5;
        }).AddEntityFrameworkStores<Registry>().AddDefaultTokenProviders();
        services.AddAntiforgery(o =>
        {
```

**Por**

```csharp
            o.Lockout.MaxFailedAccessAttempts = 5;
        }).AddEntityFrameworkStores<Registry>().AddDefaultTokenProviders();
        services.Configure<SecurityStampValidatorOptions>(o =>
            o.ValidationInterval = TimeSpan.Zero);
        services.AddSingleton<Mailbox>();
        services.AddAntiforgery(o =>
        {
```

**Em `src/Arquivo/Accounts.cs`, substitua**

```csharp
            return result.Succeeded ? Results.NoContent() : Results.Unauthorized();
        }).AllowAnonymous();
        account.MapPost("/sair", async (SignInManager<Member> sign) =>
        {
```

**Por**

```csharp
            return result.Succeeded ? Results.NoContent() : Results.Unauthorized();
        }).AllowAnonymous();
        account.MapRecovery();
        account.MapPost("/sair", async (SignInManager<Member> sign) =>
        {
```

Neste experimento escolhemos intervalo zero para validar o marcador nas requisições seguintes. Esperamos reconhecer rapidamente a mudança de senha. Isso aumenta as consultas e uma validação bem-sucedida pode renovar o tíquete. `SlidingExpiration = false` desliga a renovação deslizante normal. Se a organização exigir um limite absoluto desde o primeiro login, guarde e valide o instante original independentemente das reemissões. Consulte as [opções do Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-10.0) antes de definir o intervalo de uma aplicação real.

## Mantenha o primeiro cliente em silêncio até o fim da troca

**Arquivo `tests/Checks/RecoveryTests.cs`**

```csharp
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class RecoveryTests
{
    [Fact]
    public async Task TrocaSenhaRevogaSessaoAnteriorEInvalidaCodigo()
    {
        await using var lab = new Lab();
        using var old = lab.Browser();
        using var fresh = lab.Browser();
        var ana = await lab.Invite("ana");
        var ct = TestContext.Current.CancellationToken;
        using var login = await old.Post("/conta/entrar", ana);
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        foreach (var name in new[] { "ninguem", "ana" })
        {
            using var response = await fresh.Post("/conta/recuperar", new Ask(name));
            Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
            Assert.Empty(await response.Content.ReadAsStringAsync(ct));
        }
        var mail = lab.Services.GetRequiredService<Mailbox>();
        var code = mail.Receive("ana@example.invalid");
        var updated = ana with { Password = Lab.Secret() };
        var reset = new Reset("ana", code, updated.Password);
        using var change = await fresh.Post("/conta/redefinir", reset);
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        using var retry = await fresh.Post("/conta/redefinir", reset);
        Assert.Equal(HttpStatusCode.BadRequest, retry.StatusCode);
        using var expired = await old.GetAsync("/eu", ct);
        using var previous = await fresh.Post("/conta/entrar", ana);
        Assert.Equal(HttpStatusCode.Unauthorized, previous.StatusCode);
        using var success = await fresh.Post("/conta/entrar", updated);
        Assert.Equal(HttpStatusCode.NoContent, success.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
    }
}
```

Repare no canal de observação. Só a fábrica lê o correio. O cliente que ficou na secretaria jamais recebe a senha nova. Mesmo assim, sua próxima leitura de `/eu` precisa falhar. A tentativa de reutilizar o código verifica uma propriedade diferente da troca de senha. O teste exige ambas.

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class RecoveryTests --minimum-expected-tests 1
./m only RecoveryTests
./m test
```

## Exercício · O custo da espera

Na cópia de estudo, ajuste o intervalo do marcador para trinta minutos. Execute o caso imediatamente e procure a asserção sobre `expired`. Volte ao intervalo zero e confirme os doze casos.

**Resposta comentada.** A leitura com o cliente antigo ocorre antes das duas tentativas de entrada. Guardamos a resposta e só conferimos o status de `expired` no fim. Assim, quando essa asserção falha, o teste já verificou a recusa da senha anterior e a aceitação da nova. O intervalo longo permite que o cliente antigo seja aceito antes da próxima verificação. Já a senha antiga não serve para criar uma sessão nova. São acontecimentos diferentes. Se a pessoa apenas sair de um dispositivo sem redefinir a senha, não prometa que um tíquete copiado em outro lugar foi revogado por esse gesto.

## Quando observar o outro computador

A troca terminou e Ana conseguiu entrar com a nova credencial. Isso basta para encerrar a investigação sobre o computador antigo?

**Resposta comentada.** Guarde um cliente da sessão anterior sem fazer nova entrada. Depois da troca, use esse cliente para uma leitura protegida e compare com uma nova sessão. Se fizer um novo login nos dois, pode substituir exatamente o estado antigo que precisava observar.

**A seguir** · [A senha acertou e a porta ficou fechada](06%20-%20A%20senha%20acertou%20e%20a%20porta%20ficou%20fechada.md)
