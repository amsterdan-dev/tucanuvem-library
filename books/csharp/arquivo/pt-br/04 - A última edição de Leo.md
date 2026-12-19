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

## Observe a consequência sem depender do navegador

## Um título certo pode esconder uma edição indevida

Copie a sequência abaixo e cubra a coluna da revisão. Escreva em que ponto você consultaria a ata se a suspeita fosse uma mudança feita pela oficina.

| Momento | Título esperado | Convidado | Revisão |
| --- | --- | --- | ---: |
| Bia recebe a recusa | Ata da escola | Ninguém | 0 |
| Ana tenta convidar Bia | Ata da escola | Ninguém | 0 |
| Leo já foi convidado e tenta convidar Rui | Ata da escola | Leo | 1 |
| Leo edita | Revisada | Leo | 2 |
| Ana retira o convite | Revisada | Ninguém | 3 |
| Leo tenta editar de novo | Revisada | Ninguém | 3 |

**Conferência.** Se você olhar apenas no fim, o título escrito por Leo pode ter apagado uma alteração anterior. Consulte a primeira linha antes de tentar o convite. A função `CheckPaper` abre outro escopo para ler o que ficou gravado. Repetir a leitura depois de retirar o convite e depois da tentativa tardia permite distinguir a mudança permitida da que precisa ser recusada.

![O convite coloca Leo na revisão 1. A edição leva à 2 e a revogação à 3. A tentativa posterior mantém a revisão 3.](imagens/convite.png)

**Arquivo `tests/Checks/SharingTests.cs`**

```csharp
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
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
        const string share = "/documentos/1/convite";
        const string edit = "/documentos/1/titulo";
        await Expect(bia, edit, new Rename("Outra"), HttpStatusCode.NotFound);
        await CheckPaper("Ata da escola", null, 0);
        await Expect(ana, share, new Invite("bia"), HttpStatusCode.BadRequest);
        await CheckPaper("Ata da escola", null, 0);
        await Expect(ana, share, new Invite("leo"), HttpStatusCode.NoContent);
        Assert.Single(JsonNode.Parse(await leo.GetStringAsync("/documentos", ct))!.AsArray());
        Assert.Equal("[]", await leo.GetStringAsync("/documentos/exportar", ct));
        await Expect(leo, share, new Invite("rui"), HttpStatusCode.NotFound);
        await CheckPaper("Ata da escola", "leo", 1);
        await Expect(leo, edit, new Rename("Revisada"), HttpStatusCode.NoContent);
        await CheckPaper("Revisada", "leo", 2);
        await Expect(ana, share, new Invite(null), HttpStatusCode.NoContent);
        await CheckPaper("Revisada", null, 3);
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
}
```

A primeira história mantém três clientes separados. Cada um tem seus cookies. Ao final esperamos três mudanças, a concessão, a correção e a retirada. Uma sessão nova do EF lê o estado gravado. Se o servidor alterar a linha e só então devolver 404, o status sozinho pode enganar.

O segundo caso intercala operações de dois contextos na ordem escolhida. Assim reproduzimos a janela de concorrência sem apostar na velocidade de duas threads. Ele comprova a exceção do banco pelo EF. Para observar o 409 através do protocolo precisaríamos controlar a mesma janela durante duas chamadas HTTP.

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class SharingTests --minimum-expected-tests 2
./m only SharingTests
./m test
```

## Exercício · A permissão que cresceu sozinha

Em uma cópia, permita ao convidado a operação de exportação. Qual teste anterior ainda passa? O que o roteiro atual precisa acusar?

**Resposta comentada.** Os quatro casos de leitura do capítulo anterior começam sem convite. Continuam corretos nesse estado. O primeiro teste novo encontra a ata na exportação de Leo quando deveria receber uma lista vazia. Restaure a decisão e confira os dez casos. Uma matriz de usuários só ganha sentido quando registramos também o estado do recurso.

**A seguir** · [Uma sessão que ficou no outro computador](05%20-%20Uma%20sess%C3%A3o%20que%20ficou%20no%20outro%20computador.md)
