# 4. A última edição de Leo

Ana precisa de uma segunda leitura da ata. Leo pode consultar o arquivo e corrigir o título. A autorização termina assim que Ana retira o convite. Ele continua conectado à escola.

Desenhe uma linha do tempo. Leo abre o documento às nove. Ana revoga o acesso às nove e cinco. Leo salva às nove e seis. Em qual desses três instantes o código deve procurar o convite?

## Dê nome às operações

**Em `src/Arquivo/Permissions.cs`, substitua**

```csharp
    public static readonly Permission Read = new("read");
    public static readonly Permission Export = new("export");
}
```

**Por**

```csharp
    public static readonly Permission Read = new("read");
    public static readonly Permission Export = new("export");
    public static readonly Permission Edit = new("edit");
    public static readonly Permission Share = new("share");
}
```

**Em `src/Arquivo/Permissions.cs`, substitua**

```csharp
        var granted = need.Name switch
        {
            "read" => controls || who.Id == paper.Guest,
            "export" => controls,
            _ => false
        };
```

**Por**

```csharp
        var granted = need.Name switch
        {
            "read" or "edit" => controls || who.Id == paper.Guest,
            "export" or "share" => controls,
            _ => false
        };
```

Criamos decisões separadas para editar e compartilhar. Um convidado pode alterar o título, sem ganhar o direito de convidar uma terceira pessoa. O administrador exerce essa função apenas dentro de sua organização. O convite não entra no cookie. A decisão usa o estado do documento a cada pedido.

**Arquivo `src/Arquivo/Changes.cs`**

```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

public record Rename(string? Title);
public record Invite([property: System.Text.Json.Serialization.JsonRequired] string? Guest);

public static class Changes
{
    public static void MapChanges(this RouteGroupBuilder group)
    {
        var edits = group.MapGroup("/{id:int}").AddEndpointFilter(Accounts.Check);
        edits.MapPost("/titulo", (int id, Rename input, ClaimsPrincipal user, Registry db,
            IAuthorizationService auth, CancellationToken ct) =>
            Apply(id, user, db, auth, Permission.Edit, paper =>
            {
                if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Length > 100)
                    return false;
                paper.Title = input.Title.Trim();
                return true;
            }, ct));

        edits.MapPost("/convite", (int id, Invite input, ClaimsPrincipal user, Registry db,
            IAuthorizationService auth, CancellationToken ct) =>
            Apply(id, user, db, auth, Permission.Share, paper =>
            {
                if (input.Guest != null && Actor.Lookup(input.Guest)?.Org != paper.Org)
                    return false;
                paper.Guest = input.Guest;
                return true;
            }, ct));
    }

    private static async Task<IResult> Apply(int id, ClaimsPrincipal user, Registry db,
        IAuthorizationService auth, Permission need, Func<Paper, bool> change, CancellationToken ct)
    {
        var paper = await db.Papers.FindAsync([id], ct);
        if (paper == null || !(await auth.AuthorizeAsync(user, paper, need)).Succeeded)
            return Results.NotFound();
        if (!change(paper)) return Results.BadRequest();
        paper.Revision++;
        try
        {
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict();
        }
    }
}
```

Siga a tentativa de escrever com uma sessão válida de outra organização. Carregamos o recurso, avaliamos a operação e saímos antes de aplicar a função de mudança. Só um responsável autorizado chega à verificação da organização de destino. Enviar `guest` com valor nulo retira o convite. A propriedade precisa estar presente para que um objeto vazio não seja interpretado como revogação.

O DTO de edição contém apenas o título. Um pedido não escolhe o dono nem a organização do documento. O filtro de proteção da sessão aparece no grupo de escrita porque o navegador pode anexar o cookie em uma chamada que modifica o estado.

**Em `src/Arquivo/Cabinet.cs`, substitua**

```csharp
    public static void MapPapers(this RouteGroupBuilder group)
    {
        group.MapGet("/{id:int}", async Task<IResult> (int id, ClaimsPrincipal user,
            Registry db, IAuthorizationService auth, CancellationToken ct) =>
```

**Por**

```csharp
    public static void MapPapers(this RouteGroupBuilder group)
    {
        group.MapChanges();
        group.MapGet("/{id:int}", async Task<IResult> (int id, ClaimsPrincipal user,
            Registry db, IAuthorizationService auth, CancellationToken ct) =>
```

## O que pode acontecer entre a consulta e a gravação

Considere outra ordem. Leo já passou pela decisão de acesso quando a revogação de Ana chega ao banco. Ambos leram a revisão 1. A gravação de Ana incrementa a revisão para 2. A de Leo exige a revisão original 1. Nenhuma linha corresponde e o EF sinaliza a disputa. Uma nova tentativa precisa carregar o documento e passar pela autorização outra vez.

| Instante da revogação | Sinal esperado para Leo |
| --- | --- |
| Antes de iniciar a edição | 404, sem revelar o documento |
| Depois da leitura e antes da gravação de Leo | Conflito de concorrência, traduzido para 409 |
| Depois de a gravação de Leo terminar | A alteração anterior permanece e as seguintes são recusadas |

A [concorrência otimista do EF Core](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) depende de todos os escritores obedecerem à convenção. Uma atualização direta que retire o convidado sem avançar a revisão abriria uma lacuna.

## Um título certo pode esconder uma edição indevida

Copie a sequência abaixo e cubra a coluna da revisão. Escreva em que ponto você consultaria a ata se a suspeita fosse uma mudança feita pela oficina.

| Momento | Título esperado | Convidado | Revisão |
| --- | --- | --- | ---: |
| Bia recebe a recusa | Ata da escola | Ninguém | 0 |
| Ana tenta convidar Bia | Ata da escola | Ninguém | 0 |
| Ana convida Leo e recebe 204 | Ata da escola | Leo | 1 |
| Ana envia um formulário sem o campo do convidado e recebe 400 | Ata da escola | Leo | 1 |
| Leo já foi convidado e tenta convidar Rui | Ata da escola | Leo | 1 |
| Leo edita | Revisada | Leo | 2 |
| Ana retira o convite | Revisada | Ninguém | 3 |
| Leo tenta editar de novo | Revisada | Ninguém | 3 |

**Conferência.** Se você olhar apenas no fim, o título escrito por Leo pode ter apagado uma alteração anterior. Consulte a primeira linha antes de tentar o convite. A função `CheckPaper` abre outro escopo para ler o que ficou gravado. Repetir a leitura depois de retirar o convite e depois da tentativa tardia permite distinguir a mudança permitida da que precisa ser recusada.

![O convite coloca Leo na revisão 1. A edição leva à 2 e a revogação à 3. A tentativa posterior mantém a revisão 3.](imagens/convite.png)

## Escolha o instante da revogação

Duas pessoas clicando ao mesmo tempo podem acabar atendidas uma depois da outra. Vamos escolher a ordem das ações no teste. A edição de Leo vai chegar ao ponto de gravar. Nesse momento vamos segurá-la, retirar o convite em outra sessão e só então deixá-la continuar.

O EF Core oferece [interceptadores](https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/interceptors). Um interceptador de gravação pode observar a chamada de `SaveChangesAsync` antes do envio ao banco. A propriedade `Hook` abaixo permite instalar um interceptador só na bancada deste teste. [`ConfigureDbContext`](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/#configuredbcontext-for-configuration-composition) acrescenta essa configuração ao contexto que já usa o SQLite. As outras bancadas continuam com a mesma configuração.

**Em `tests/Checks/Lab.cs`, substitua**

```csharp
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("DataDir", dir);
```

**Por**

```csharp
    public Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? Hook { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("DataDir", dir);
        if (Hook is { } hook)
            builder.ConfigureServices(services =>
                services.ConfigureDbContext<Registry>(options => options.AddInterceptors(hook)));
    }
```

Siga os dois sinais do teste. `Waiting` avisa que o título de Leo já passou pela autorização. `Resume` libera a gravação depois da resposta de Ana. Se pausássemos toda gravação, impediríamos a própria revogação de terminar. O interceptador procura apenas o título marcado para a experiência.

**Arquivo `tests/Checks/SharingTests.cs`**

```csharp
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class SharingTests
{
    [Fact]
    public async Task RevogaSemEncerrarASessao()
    {
        await using var lab = new Lab();
        using var ana = lab.Browser();
        using var leo = lab.Browser();
        using var bia = lab.Browser();
        var ct = TestContext.Current.CancellationToken;
        async Task Expect(HttpClient client, string path, object body, HttpStatusCode expected)
        {
            using var result = await client.Post(path, body);
            Assert.Equal(expected, result.StatusCode);
        }
        await Expect(ana, "/conta/entrar", await lab.Invite("ana"), HttpStatusCode.NoContent);
        await Expect(leo, "/conta/entrar", await lab.Invite("leo"), HttpStatusCode.NoContent);
        await Expect(bia, "/conta/entrar", await lab.Invite("bia"), HttpStatusCode.NoContent);
        async Task CheckPaper(string title, string? guest, int revision)
        {
            using var check = lab.Services.CreateScope();
            var stored = await check.ServiceProvider.GetRequiredService<Registry>()
                .Papers.AsNoTracking().SingleAsync(p => p.Id == 1, ct);
            Assert.Equal(title, stored.Title);
            Assert.Equal(guest, stored.Guest);
            Assert.Equal(revision, stored.Revision);
        }
        async Task CheckReading(HttpStatusCode status, string? title = null)
        {
            using var result = await leo.GetAsync("/documentos/1", ct);
            Assert.Equal(status, result.StatusCode);
            if (title == null) return;
            var doc = JsonNode.Parse(await result.Content.ReadAsStringAsync(ct))!;
            Assert.Equal(1, doc["id"]!.GetValue<int>());
            Assert.Equal(title, doc["title"]!.GetValue<string>());
        }
        const string share = "/documentos/1/convite";
        const string edit = "/documentos/1/titulo";
        await CheckReading(HttpStatusCode.NotFound);
        await Expect(bia, edit, new Rename("Outra"), HttpStatusCode.NotFound);
        await CheckPaper("Ata da escola", null, 0);
        await Expect(ana, share, new Invite("bia"), HttpStatusCode.BadRequest);
        await CheckPaper("Ata da escola", null, 0);
        await Expect(ana, share, new Invite("leo"), HttpStatusCode.NoContent);
        await Expect(ana, share, new { }, HttpStatusCode.BadRequest);
        await CheckPaper("Ata da escola", "leo", 1);
        await CheckReading(HttpStatusCode.OK, "Ata da escola");
        Assert.Single(JsonNode.Parse(await leo.GetStringAsync("/documentos", ct))!.AsArray());
        Assert.Equal("[]", await leo.GetStringAsync("/documentos/exportar", ct));
        await Expect(leo, share, new Invite("rui"), HttpStatusCode.NotFound);
        await CheckPaper("Ata da escola", "leo", 1);
        await Expect(leo, edit, new Rename("Revisada"), HttpStatusCode.NoContent);
        await CheckPaper("Revisada", "leo", 2);
        await CheckReading(HttpStatusCode.OK, "Revisada");
        await Expect(ana, share, new Invite(null), HttpStatusCode.NoContent);
        await CheckPaper("Revisada", null, 3);
        await CheckReading(HttpStatusCode.NotFound);
        await Expect(leo, edit, new Rename("Tardia"), HttpStatusCode.NotFound);
        Assert.Equal("[]", await leo.GetStringAsync("/documentos", ct));
        await CheckPaper("Revisada", null, 3);
    }

    [Fact]
    public async Task DecisaoAntigaNaoSobrescreveRevogacao()
    {
        await using var lab = new Lab();
        using var a = lab.Services.CreateScope();
        using var b = lab.Services.CreateScope();
        var ct = TestContext.Current.CancellationToken;
        var owner = a.ServiceProvider.GetRequiredService<Registry>();
        var editor = b.ServiceProvider.GetRequiredService<Registry>();
        var paper = await owner.Papers.SingleAsync(p => p.Id == 1, ct);
        paper.Guest = "leo";
        paper.Revision++;
        await owner.SaveChangesAsync(ct);
        var copy = await editor.Papers.SingleAsync(p => p.Id == 1, ct);
        paper.Guest = null;
        paper.Revision++;
        await owner.SaveChangesAsync(ct);
        copy.Title = "Tardia";
        copy.Revision++;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => editor.SaveChangesAsync(ct));
    }

    private sealed class Pause : SaveChangesInterceptor
    {
        public TaskCompletionSource Waiting { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Resume { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData data, InterceptionResult<int> result, CancellationToken ct = default)
        {
            if (data.Context!.ChangeTracker.Entries<Paper>()
                .Any(x => x.State == EntityState.Modified && x.Entity.Title == "Em espera"))
            {
                Waiting.TrySetResult();
                await Resume.Task.WaitAsync(TimeSpan.FromSeconds(30), ct);
            }
            return result;
        }
    }

    [Fact]
    public async Task ConflitoDuranteAEdicaoERecusaNaTentativaSeguinte()
    {
        var ct = TestContext.Current.CancellationToken;
        var pause = new Pause();
        await using var lab = new Lab { Hook = pause };
        using var ana = lab.Browser();
        using var leo = lab.Browser();
        const string share = "/documentos/1/convite";
        const string edit = "/documentos/1/titulo";
        using var owner = await ana.Post("/conta/entrar", await lab.Invite("ana"));
        using var guest = await leo.Post("/conta/entrar", await lab.Invite("leo"));
        owner.EnsureSuccessStatusCode();
        guest.EnsureSuccessStatusCode();
        using var invite = await ana.Post(share, new Invite("leo"));
        Assert.Equal(HttpStatusCode.NoContent, invite.StatusCode);
        var pending = leo.Post(edit, new Rename("Em espera"));
        try
        {
            await pause.Waiting.Task.WaitAsync(TimeSpan.FromSeconds(30), ct);
            using var revoke = await ana.Post(share, new Invite(null));
            Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        }
        finally
        {
            pause.Resume.TrySetResult();
        }
        using var conflict = await pending;
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        using var retry = await leo.Post(edit, new Rename("Tardia"));
        Assert.Equal(HttpStatusCode.NotFound, retry.StatusCode);
        using var check = lab.Services.CreateScope();
        var paper = await check.ServiceProvider.GetRequiredService<Registry>()
            .Papers.AsNoTracking().SingleAsync(p => p.Id == 1, ct);
        Assert.Equal("Ata da escola", paper.Title);
        Assert.Null(paper.Guest);
        Assert.Equal(2, paper.Revision);
    }
}
```

Antes de seguir, imagine que Leo vê a ata na lista mas não consegue abrir o documento. Qual teste detectaria isso? `CheckReading` consulta o documento individual. Ele espera 404 antes do convite, 200 com o título original durante a concessão, 200 com o novo título depois da edição e 404 depois da revogação.

A primeira história mantém três clientes separados. Cada um tem seus cookies. Ao final esperamos três mudanças, a concessão, a correção e a retirada. Uma sessão nova do EF lê o estado gravado. Se o servidor alterar a linha e só então devolver 404, o status sozinho pode enganar.

O segundo caso intercala operações de dois contextos e exige a exceção do EF. Ainda poderíamos devolver um status errado a Leo ao tratar a exceção. É o terceiro teste que atravessa a rota e exige `409` para o pedido em andamento. Quando ele envia outro pedido, o servidor já encontra a ata sem convite e responde `404`. A leitura final confere se apenas a concessão e a revogação aumentaram a revisão.

As esperas têm limite para que um defeito no teste não prenda a suíte. O limite não decide a ordem. Quem decide são os dois sinais. O `finally` libera a edição mesmo quando falha uma verificação. Para experimentar, troque apenas a resposta do `catch` em `Changes` por `Results.NotFound()`. O teste do banco ainda passa. O terceiro deve encontrar `404` no lugar do `409`. Restaure antes de prosseguir.

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class SharingTests --minimum-expected-tests 3
./m only SharingTests
./m test
```

## Exercício · A permissão que cresceu sozinha

Em uma cópia, permita ao convidado a operação de exportação. Qual teste anterior ainda passa? O que o roteiro atual precisa acusar?

**Resposta comentada.** Os quatro casos de leitura do capítulo anterior começam sem convite. Continuam corretos nesse estado. O primeiro teste novo encontra a ata na exportação de Leo quando deveria receber uma lista vazia. Restaure a decisão e confira os onze casos. Uma matriz de usuários só ganha sentido quando registramos também o estado do recurso.

**A seguir** · [Uma sessão que ficou no outro computador](05%20-%20Uma%20sess%C3%A3o%20que%20ficou%20no%20outro%20computador.md)
