# 2. Quem voltou com o cookie

Ana atualizou a página e o balcão disse “Olá, Ana”. Ela havia digitado a senha uma única vez. Onde estava a prova de identidade na segunda conversa? Se a sua resposta é “na senha salva pelo navegador”, faça a próxima previsão. Qual segredo o servidor precisa receber em `GET /quem`?

**Se estiver montando à mão**, salve agora os arquivos de “Arquivos da etapa”, no fim da página, em `aulas/02/`. Mantenha as etapas anteriores.

## Três objetos que não se substituem

Abra `aulas/02/Identidade.cs`. Em `Cadastrar`, a bancada gera 24 bytes aleatórios e entrega a senha à pessoa fictícia. A conta conserva o resultado de `HashPassword`. O método inclui os dados de que o verificador precisa para repetir a derivação, inclusive um sal. O sal permite que duas ocorrências da mesma senha produzam registros diferentes. O custo da derivação torna cada conferência mais cara. É uma despesa útil que também precisamos orçar no capítulo 8.

Com duas contas e uma só execução, cabe um dicionário. Ele será recriado ao iniciar outra aula. Para contas reais precisaríamos de persistência, recuperação segura de acesso, segundo fator e gestão de tentativas. Avalie um provedor de identidade ou o ASP.NET Core Identity completo. Aqui usamos apenas seu [PasswordHasher](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.identity.passwordhasher-1?view=aspnetcore-10.0).

No arquivo `Program.cs`, siga a ordem das chamadas. O login recebe usuário, senha e uma prova de origem que vamos abrir no capítulo seguinte. A senha candidata passa por `VerifyHashedPassword`. Mesmo quando falta a conta, o laboratório compara com um registro de referência e recusa a entrada. Isso evita um atalho grosseiro de processamento. Não medimos equivalência de tempo. Em uma base duradoura trataríamos também `SuccessRehashNeeded` para atualizar registros antigos depois de uma autenticação bem-sucedida.

O segundo objeto é o **bilhete**. Depois da conferência, o servidor cria uma identidade com um nome e um esquema. Procure estas linhas na implementação.

```csharp
var identidade = new ClaimsIdentity([new Claim(ClaimTypes.Name, dados.Nome)], "sessao");
await c.SignInAsync("sessao", new ClaimsPrincipal(identidade));
```

Uma declaração, ou `claim`, é uma informação que a aplicação aceita sobre a pessoa. O nome aqui vem da chave de uma conta comparada por igualdade exata. Em um sistema no qual Ana pode trocar o apelido, prefira um identificador estável. Uma mudança de nome não deveria deixar recibos sem dona.

O terceiro objeto é o **cookie**. O esquema protege o bilhete com Data Protection e o envia em `Set-Cookie`. O cliente guarda o cookie e o reapresenta. Em `/quem`, `UseAuthentication` tenta reconstituir a identidade e `RequireAuthorization` exige que ela exista. A [documentação de cookies do ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/cookie?view=aspnetcore-10.0) descreve esse percurso.

## Decida quanto vale uma cópia

Configure como em `Identidade.Configurar`. `Secure` restringe o envio a HTTPS. `HttpOnly` impede leitura direta do cookie por scripts da página. `SameSite.Strict` restringe o trânsito entre sites, inclusive em certos retornos legítimos. O prefixo `__Host-` exige em navegadores compatíveis um cookie seguro, de caminho raiz e sem domínio compartilhado. Nosso teste usa `HttpClient`. Ele verifica o protocolo e a continuidade das sessões, com alcance diferente de um navegador.

Escolhemos trinta minutos sem renovação deslizante. Uma pessoa ativa pode precisar se identificar de novo no meio do trabalho. Em compensação, uma cópia do bilhete tem um prazo previsível. Uma sessão mantida em banco facilitaria revogação imediata, com uma consulta adicional ou uma estratégia de cache. Guarde essa diferença para o plantão de troca de senha.

## Oficina de identidade

Na sua cópia da aula 02, acrescente uma verificação logo depois de obter `ta` e antes de obter `tb`. Nesse instante Ana acabou de entrar. Bia já tentou entrar com uma senha incorreta. Escreva a chamada completa que prova que a segunda pessoa continua fora, mesmo que a primeira esteja dentro. A seguir, compare com esta linha.

```csharp
await Http(bia, "GET", "/quem", 401, "bia ainda fora");
```

A posição importa. Depois do login de Bia, o mesmo resultado seria um defeito. Também não troque `bia` por um cliente recém-criado. O cliente que tentou a senha errada precisa ser o observado. O código do pacote verifica a resposta de recusa. Sua extensão verifica também o estado que ela deixou.

## Siga as duas caixas de correio

Em `Program.cs` crie mentalmente uma coluna por cliente. `lab.Cliente()` dá a cada um seu próprio manipulador HTTP. Antes de executar, escreva onde se espera 401 e onde se espera o nome.

```bash
docker compose run --rm -T dev bash montar 02 aula
```

Pelo atalho, `./m aula 02` executa a mesma prova. Procure `OK 02 · 401, credencial recusada e duas sessões` e saída zero.

Bia começa anônima. `/quem` devolve 401, sem redirecionar para uma tela de login. A senha incorreta também recebe 401. Os logins válidos respondem 204. A leitura seguinte de cada cliente deve recuperar seu próprio nome. Só o cookie acompanha a leitura. Se o controle válido também recebe 401, confira primeiro se o mesmo cliente reapresentou o cookie e se a conexão usou HTTPS.

`./m erro 02` troca no observador a expectativa sobre Ana. Procure `regra sessao` e código 42. Volte a `./m aula 02`. A falha mostra que conferimos a identidade devolvida, além do status. Ainda não tentamos abrir um recibo.

## Mude uma coisa

Como provar que houve continuidade, se os dois clientes puderem compartilhar o mesmo manipulador por engano? Primeiro pense no efeito do segundo login sobre o primeiro. Depois imagine um tablet de atendimento que passa de mão em mão.

**Comentário.** Leia Ana de novo depois da entrada de Bia. Um único recipiente de cookies pode substituir o bilhete da primeira pessoa e ainda produzir dois status 200. No tablet, a troca de operador exige encerramento de sessão e limpeza do estado visível. Guardar a tela de Ana enquanto se troca o cookie já expõe informação. Na próxima conversa o navegador terá outro papel delicado. Ele sabe quando enviar um cookie, mas isso não diz quem quis fazer o pedido.

## Arquivos da etapa

Um cookie válido basta para decidir quem voltou? Compare a identidade reconstituída com o nome que o cliente esperava. Nesta prova vamos trocar a expectativa.

Guarde estes arquivos em `aulas/02/`. O arquivo `defeito` é entrada de `montar`. Não o execute contra os originais.

### Arquivo `aulas/02/Identidade.cs`

```csharp
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Antiforgery;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using static Checar;

public record Entrada(string Nome, string Senha);

public sealed class Identidade
{
    readonly PasswordHasher<string> hasher = new();
    readonly Dictionary<string,string> contas = new();

    public void Configurar(WebApplicationBuilder builder)
    {
        builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo("/chaves"))
            .SetApplicationName("Cofre.Lab");
        builder.Services.AddAuthentication("sessao").AddCookie("sessao", o => {
            o.Cookie.Name = "__Host-cofre";
            o.Cookie.HttpOnly = true;
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            o.SlidingExpiration = false;
            o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
        });
        builder.Services.AddAuthorization();
        builder.Services.AddAntiforgery(o => {
            o.HeaderName = "X-Cofre";
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
    }

    public string Cadastrar(string nome)
    {
        var senha = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        contas.Add(nome, hasher.HashPassword(nome, senha));
        return senha;
    }

    public async Task<IResult> Entrar(HttpContext c, Entrada dados)
    {
        if (string.IsNullOrEmpty(dados.Nome) || string.IsNullOrEmpty(dados.Senha))
            return Results.Unauthorized();
        var existe = contas.TryGetValue(dados.Nome, out var hash);
        var resultado = hasher.VerifyHashedPassword(hash is null ? "ana" : dados.Nome,
            hash ?? contas["ana"], dados.Senha);
        if (!existe || resultado == PasswordVerificationResult.Failed) return Results.Unauthorized();
        var identidade = new ClaimsIdentity([new Claim(ClaimTypes.Name, dados.Nome)], "sessao");
        await c.SignInAsync("sessao", new ClaimsPrincipal(identidade));
        return Results.NoContent();
    }

    public static async ValueTask<object?> Origem(EndpointFilterInvocationContext ctx,
        EndpointFilterDelegate proximo)
    {
        var c = ctx.HttpContext;
        var defesa = c.RequestServices.GetRequiredService<IAntiforgery>();
        if (!await defesa.IsRequestValidAsync(c)) return Results.BadRequest();
        return await proximo(ctx);
    }

    public static async Task<string> Login(HttpClient cliente, string nome, string senha)
    {
        var token = await Http(cliente, "GET", "/ficha", 200, "ficha");
        await Http(cliente, "POST", "/entrar", 204, "entrada",
            JsonSerializer.Serialize(new Entrada(nome, senha)), token);
        return await Http(cliente, "GET", "/ficha", 200, "nova ficha");
    }
}
```

### Arquivo `aulas/02/Program.cs`

```csharp
using static Checar;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;

using var lab = new Laboratorio();
var builder = lab.Config;
var identidade = new Identidade();
identidade.Configurar(builder);
var senhaAna = identidade.Cadastrar("ana");
var senhaBia = identidade.Cadastrar("bia");
await using var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/pronto", () => Results.NoContent());
app.MapGet("/ficha", (HttpContext c, IAntiforgery a) => Results.Text(a.GetAndStoreTokens(c).RequestToken!));
var entrar = app.MapPost("/entrar", identidade.Entrar).AddEndpointFilter(Identidade.Origem);
app.MapGet("/quem", (HttpContext c) => Results.Text(c.User.Identity!.Name!)).RequireAuthorization();
await app.StartAsync();
try
{
    using var ana = lab.Cliente();
    using var bia = lab.Cliente();
    await Http(ana, "GET", "/pronto", 204, "pulso");
    await Http(bia, "GET", "/quem", 401, "anonima");
    var inicial = await Http(bia, "GET", "/ficha", 200, "antes");
    await Http(bia, "POST", "/entrar", 401, "credencial", """{"nome":"bia","senha":"outra"}""", inicial);
    var ta = await Identidade.Login(ana, "ana", senhaAna);
    var tb = await Identidade.Login(bia, "bia", senhaBia);
    Exigir(await Http(ana, "GET", "/quem", 200, "ana") == "ana", "sessao");
    Exigir(await Http(bia, "GET", "/quem", 200, "bia") == "bia", "sessao bia");
    Console.WriteLine("OK 02 · 401, credencial recusada e duas sessões");
}
catch (InvalidOperationException e) when (e.Message.StartsWith("regra "))
{
    Console.Error.WriteLine(e.Message);
    return 42;
}
finally { await app.StopAsync(); }
return 0;
```

### Arquivo `aulas/02/defeito`

```bash
sed -i 's/== "ana", "sessao"/== "bia", "sessao"/' "$1/Program.cs"
```

---

[A porta que responde](01%20-%20A%20porta%20que%20responde.md) · [Sumário](Sum%C3%A1rio.md) · [Um pedido feito em meu nome](03%20-%20Um%20pedido%20feito%20em%20meu%20nome.md)
