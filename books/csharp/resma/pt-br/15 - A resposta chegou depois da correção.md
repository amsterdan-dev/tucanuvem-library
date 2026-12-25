# 15. A resposta chegou depois da correção

A e B leem a revisão 2. B grava a 3. A envia uma correção baseada na 2. Se o servidor aceitar, o histórico da conversa anda para trás. Desenhe duas linhas verticais. Marque a leitura e a gravação de cada lado. Agora ponha as duas leituras **dentro do servidor**, antes de qualquer gravação. Por que um único `if` no C# não basta?

## A versão viaja e o banco decide

Uma etiqueta HTTP forte como `"2"` identifica a versão lida. A API aceita uma única etiqueta numérica. Ausência pede a condição (428), uma condição que perdeu a validade pede nova leitura (412). A página tradicional já envia o mesmo número em campo oculto.

**Em `src/Resma.Web/Dados/ResmaDb.cs`, substitua**

```csharp
        b.Entity<Ficha>().Property(f => f.Dados).HasColumnType("jsonb");
```

**Por**

```csharp
        b.Entity<Ficha>().Property(f => f.Dados).HasColumnType("jsonb");
        b.Entity<Ficha>().Property(f => f.Revisao).IsConcurrencyToken();
```

**Em `src/Resma.Web/Comercial/Edicao.cs`, substitua**

```csharp
            if (versao == null) return 409;
```

**Por**

```csharp
            if (versao == null) return 409;
            if (versao != f.Revisao) return 412;
```

**Em `src/Resma.Web/Comercial/Edicao.cs`, substitua**

```csharp
        await db.SaveChangesAsync();
```

**Por**

```csharp
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return 412; }
        catch (DbUpdateException e) when (e.InnerException is Npgsql.PostgresException { SqlState: "23505" })
        { return 409; }
```

`IsConcurrencyToken` leva o valor original ao WHERE do UPDATE. Se outra conexão venceu o intervalo entre leitura e escrita, zero linhas mudam e o EF lança a exceção. Duas criações simultâneas colidem na chave única, um conflito diferente.

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
        app.MapPut("/orcamentos/{id:int}", async (int id, ResmaDb db, Sessao s, Pedido p) =>
            Results.StatusCode(await Edicao.Salvar(db, s, id, p, 1)));
        app.MapGet("/orcamentos/{id:int}", async (int id, ResmaDb db, Sessao s) =>
            await db.Fichas.FindAsync(s.Empresa, id) is { } f ? Results.Ok(f) : Results.NotFound());
```

**Por**

```csharp
        app.MapPut("/orcamentos/{id:int}", async (int id, ResmaDb db, Sessao s, Pedido p, HttpContext c) =>
        {
            var tag = c.Request.Headers.IfMatch.ToString();
            if (tag.Length == 0) return Results.StatusCode(428);
            if (!int.TryParse(tag.Trim('"'), out int v) || tag != $"\"{v}\"" || v < 1)
                return Results.BadRequest();
            return Results.StatusCode(await Edicao.Salvar(db, s, id, p, v));
        });
        app.MapGet("/orcamentos/{id:int}", async (int id, ResmaDb db, Sessao s, HttpContext c) =>
        {
            var f = await db.Fichas.FindAsync(s.Empresa, id);
            if (f == null) return Results.NotFound();
            c.Response.Headers.ETag = $"\"{f.Revisao}\"";
            return Results.Ok(f);
        });
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            return Results.Ok(new { f.Revisao, resultado });
```

**Por**

```csharp
            if (!await db.Fichas.AsNoTracking().AnyAsync(x =>
                x.Empresa == s.Empresa && x.Id == id && x.Revisao == f.Revisao, ct))
                return Results.StatusCode(412);
            return Results.Ok(new { f.Revisao, resultado });
```

Não segure uma transação durante a inferência. O EF já devolveu a conexão depois da leitura. `FindAsync` outra vez poderia devolver a instância antiga. A consulta de existência obriga nova comparação no banco. Ainda pode haver outra alteração logo depois. Por isso também validamos a gravação.

## Um laboratório que pode recomeçar

Faça `./m dotnet restore src/Resma.Web` antes de `./m dotnet ef migrations add Concorrencia --project src/Resma.Web` e `./m migrar`. A migração pode ter operações vazias. A regra mudou no mapeamento. Para testar com outro banco, prepare o ambiente a seguir. Ele não publica portas. A aplicação de teste usa a conta administrativa apenas dentro do banco novo para aplicar migrações. O navegador simulado lê o token como o formulário real.

**Arquivo `compose.test.yaml`**

```yaml
services:
  db:
    image: pgvector/pgvector:1.0.0-pg18
    environment:
      POSTGRES_DB: provas
      POSTGRES_PASSWORD: prova-local
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "postgres", "-d", "provas"]
      interval: 2s
      retries: 40
  testes:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    working_dir: /work
    user: "${DONO:?defina DONO}"
    volumes: [".:/work", "./.perfil:/perfil"]
    tmpfs: ["/work/.entrega:mode=0700"]
    environment:
      HOME: /perfil
      DOTNET_CLI_HOME: /perfil
      ASPNETCORE_ENVIRONMENT: Development
      RESMA_ENSAIO: "sim"
      ConnectionStrings__Banco: Host=db;Database=provas;Username=postgres;Password=prova-local
    depends_on:
      db: {condition: service_healthy}
    command: dotnet run --project tests/Resma.Tests
```

**Arquivo `tests/Resma.Tests/Fluxo.cs`**

```csharp
global using System.Net;
global using System.Net.Http.Json;
global using Microsoft.AspNetCore.Mvc.Testing;
global using Microsoft.EntityFrameworkCore;
global using Microsoft.Extensions.DependencyInjection;
using System.Text.RegularExpressions;

public partial class Fluxo
{
    public static bool Ativo => Environment.GetEnvironmentVariable("RESMA_ENSAIO") == "sim" &&
        Environment.GetEnvironmentVariable("ConnectionStrings__Banco") is string conexao &&
        new Npgsql.NpgsqlConnectionStringBuilder(conexao).Database == "provas";
    static async Task<HttpClient> Entrar(WebApplicationFactory<Program> app, string nome)
    {
        var c = app.CreateClient();
        var pagina = await c.GetStringAsync("/entrar");
        var token = Regex.Match(pagina, "__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)").Groups[1].Value;
        var r = await c.PostAsync("/entrar", new FormUrlEncodedContent(new Dictionary<string,string>
            { ["nome"] = nome, ["__RequestVerificationToken"] = token }));
        r.EnsureSuccessStatusCode();
        var dados = await c.GetFromJsonAsync<System.Text.Json.JsonElement>("/sessao");
        c.DefaultRequestHeaders.Add("X-CSRF", dados.GetProperty("token").GetString());
        return c;
    }

    [Fact(Skip = "Use ./m integrar", SkipUnless = nameof(Ativo))]
    public async Task Turno()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var escopo = app.Services.CreateScope();
        var ct = TestContext.Current.CancellationToken;
        var db = escopo.ServiceProvider.GetRequiredService<ResmaDb>();
        Assert.Equal("provas", db.Database.GetDbConnection().Database);
        await db.Database.MigrateAsync(ct);
        await Sessao.Preparar(app.Services, true);
        using var a = await Entrar(app, "Clara");
        using var b = await Entrar(app, "Bia");
        using var n = await Entrar(app, "Nara");
        const string url = "/orcamentos/7";
        var p = new Pedido("Ipê", ["Três resmas e duas caixas de canetas. Chega sexta?"],
            [new(1, "P75-R", 3), new(2, "AZ-C", 2)]);
        Assert.Equal(HttpStatusCode.Created,
            (await a.PostAsJsonAsync("/orcamentos?numero=7", p, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync(url, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await n.PostAsync(url+"/sugestoes", null, ct)).StatusCode);
        Assert.Equal(428, (int)(await a.PutAsJsonAsync(url, p, ct)).StatusCode);
        var tag = (await a.GetAsync(url, ct)).Headers.ETag!;
        var atrasada = await db.Fichas.SingleAsync(ct);
        a.DefaultRequestHeaders.IfMatch.Add(tag);
        p = p with { Bairro = "Centro", Completo = true };
        Assert.True((await a.PutAsJsonAsync(url, p, ct)).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await a.PutAsJsonAsync(url, p, ct)).StatusCode);
        atrasada.Revisao++;
        atrasada.Dados = System.Text.Json.JsonSerializer.Serialize(p with { Comprador = "Cedro" });
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync(ct));
        db.ChangeTracker.Clear();
        Assert.Equal("Ipê", (await db.Fichas.AsNoTracking().SingleAsync(ct)).Ler().Comprador);
        Assert.Equal(2, (await db.Fichas.AsNoTracking().SingleAsync(ct)).Revisao);
    }
}
```

A prova usa sessões separadas. Cada execução requer um banco vazio.

```bash
export DONO="$(id -u):$(id -g)"
mkdir -p .perfil .entrega
chmod 700 .entrega
TESTE="resma-teste-$RANDOM-$RANDOM"
docker compose -p "$TESTE" -f compose.test.yaml run --rm -T testes
echo "$TESTE"
docker compose -p "$TESTE" -f compose.test.yaml down -v
```

Confira o nome descartável antes de `down -v`. A opção remove volumes daquela prova. O atalho reserva um nome por execução e faz a desmontagem também quando o teste falha.

**Em `m`, substitua**

```bash
  preparar) dc build dev ;;
```

**Por**

```bash
  preparar) dc build dev ;;
  integrar)
    TESTE="resma-teste-$RANDOM-$RANDOM"
    teste() { dc -p "$TESTE" -f compose.test.yaml "$@"; }
    echo "Banco descartável $TESTE"
    trap 'teste down -v' EXIT
    teste run --rm -T testes ;;
```

O cenário usa a autorização explícita de ensaio e compara o nome exato da base, inclusive na conexão efetiva. `provas2` não serve. Um dos contextos lê antes do primeiro PUT. Quando tenta gravar depois, o banco precisa recusar a linha desatualizada. Os dois PUTs sozinhos poderiam passar mesmo sem `IsConcurrencyToken`, porque o segundo chegaria depois da primeira gravação e o `if` já o barraria.

Execute `./m integrar`. Em uma cópia, retire só `.IsConcurrencyToken()` e repita. Procure a ausência da exceção esperada ou o aviso de modelo divergente do EF. Restaure e repita com banco limpo. Em `./m testar` a jornada de banco fica pulada. Na integração precisa passar. Retome `./m web` em A e abra de novo as duas abas como Clara. Grave em B, tente salvar em A, confira a recusa e reabra a ficha. Compare os textos antes de mesclar. Experimente o mesmo com a sugestão em andamento. Nunca descarte a revisão vencedora para “resolver” o erro.

**E se dois colegas fizerem a mesma alteração?** O conteúdo igual não prova que a intenção é a mesma. Por ora, a primeira gravação passa e a segunda recebe 412. Quando uma aprovação tiver efeito definitivo, precisaremos distinguir uma repetição da mesma ação de uma segunda ação.

[Sumário](Sum%C3%A1rio.md) · [O cliente diz sulfite](16%20-%20O%20cliente%20diz%20sulfite.md)
