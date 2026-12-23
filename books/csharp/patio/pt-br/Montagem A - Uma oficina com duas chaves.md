# Uma oficina com duas chaves

A pessoa que atualiza tarefas pode apagar o catálogo de peças? Se a única barreira estiver na tela, basta outro caminho até o banco para atravessá-la. Monte primeiro o lado que precisa continuar dizendo “não” mesmo se a tela errar.

Esta trilha reproduz o diretório de estudo. Salve as partes na ordem das páginas de montagem. Os blocos de arquivo são conteúdo para o editor. Termine as sete partes antes de retornar ao primeiro capítulo, pois o laboratório usa roteiros espalhados entre elas. Não envie a configuração a um provedor, não instale serviços no computador e não rode os arquivos SQL em um banco existente. O roteiro local vai preparar recursos descartáveis.

## O primeiro diretório

Use Bash, um editor e Docker com Compose para contêineres Linux. No Windows, use o Bash do WSL integrado ao Docker. A primeira construção precisa de internet. Parta de uma pasta nova, sem arquivos de outra edição. Se `mkdir` avisar que o nome já existe, escolha outro. Entre na pasta que acabou de criar.

```bash
mkdir patio
cd patio
docker version
docker compose version
```

Cada título **Arquivo** ou **Executável** dá o caminho a partir dessa pasta. Crie as subpastas no editor e salve apenas o bloco seguinte, sem as cercas de Markdown, em UTF-8 sem BOM, com fins de linha Unix (LF). Preserve pontos iniciais e maiúsculas. Termine a última linha com LF, salvo onde estiver indicado “sem quebra final”. Se o editor acrescentar uma quebra ao JSON, os bytes mudam, embora o conteúdo lido seja o mesmo. Os demais blocos desta montagem são comandos para o terminal.

## Antes do primeiro dado

Mantenha credenciais, cópias e medidas reais fora do diretório de estudo. Comece com os arquivos de exclusão e a licença do exemplo. A licença do código não altera os termos das bibliotecas obtidas durante a construção.

### Arquivo `.gitignore`

```text
.env
.estado/
.segredos/
*.dump
**/bin/
**/obj/
**/node_modules/
**/.output/
**/.tanstack/
**/routeTree.gen.ts
**/.pacotes/
caderno/
**/.cache/
*.tar.gz
```

### Arquivo `LICENSE-CODE.txt`

```text
Tucanuvem · Código próprio dos projetos e exemplos dos livros

Este aviso abrange o código original da coleção, inclusive os exemplos nos capítulos.
Os textos, capas, ilustrações e materiais de terceiros têm condições próprias.
Consulte https://tucanuvem.up.railway.app/termos e os avisos específicos de cada projeto.

MIT License

Copyright (c) 2026 Amsterdan Vasconcelos (Tucanuvem)

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## A fronteira no banco

Em `papeis.sql` compare quem é dono de cada banco com quem pode entrar nele. Depois siga o nome de um papel até o teste de permissões. Uma consulta recusada pelo banco errado seria uma boa notícia apenas se a consulta no banco certo também funcionasse.

### Arquivo `db/papeis.sql`

```sql
\set ON_ERROR_STOP on
REVOKE CONNECT ON DATABASE postgres FROM PUBLIC;
REVOKE CONNECT ON DATABASE template1 FROM PUBLIC;
\set chave `cat /run/secrets/tarefas`
CREATE ROLE dono_tarefas NOLOGIN;
CREATE ROLE app_tarefas LOGIN PASSWORD :'chave' CONNECTION LIMIT 12;
\unset chave
CREATE DATABASE tarefas OWNER dono_tarefas;
REVOKE ALL ON DATABASE tarefas FROM PUBLIC;
GRANT CONNECT ON DATABASE tarefas TO app_tarefas;
\set chave `cat /run/secrets/catalogo`
CREATE ROLE dono_catalogo NOLOGIN;
CREATE ROLE app_catalogo LOGIN PASSWORD :'chave' CONNECTION LIMIT 12;
\unset chave
CREATE DATABASE catalogo OWNER dono_catalogo;
REVOKE ALL ON DATABASE catalogo FROM PUBLIC;
GRANT CONNECT ON DATABASE catalogo TO app_catalogo;
\connect tarefas
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
ALTER ROLE app_tarefas IN DATABASE tarefas SET statement_timeout='3500ms';
\connect catalogo
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
ALTER ROLE app_catalogo IN DATABASE catalogo SET statement_timeout='3500ms';
```

### Arquivo `db/01.sql`

```sql
\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout='2s';
SET LOCAL ROLE :"dono";
CREATE SCHEMA IF NOT EXISTS patio;
CREATE TABLE IF NOT EXISTS patio.categorias(
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  nome varchar(40) NOT NULL UNIQUE
);
CREATE TABLE IF NOT EXISTS patio.itens(
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  nome varchar(90) NOT NULL,
  categoria integer NOT NULL REFERENCES patio.categorias,
  arquivo bytea CHECK(octet_length(arquivo)<=65536)
);
GRANT USAGE ON SCHEMA patio TO :"usuario";
GRANT SELECT, INSERT, UPDATE(nome) ON patio.categorias TO :"usuario";
GRANT SELECT, INSERT, UPDATE(arquivo) ON patio.itens TO :"usuario";
COMMIT;
```

### Arquivo `db/02.sql`

```sql
\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout='2s';
SET LOCAL ROLE :"dono";
ALTER TABLE patio.itens ADD COLUMN IF NOT EXISTS origem text NOT NULL DEFAULT 'ateliê';
COMMIT;
```

### Arquivo `db/conferir.sql`

```sql
\set ON_ERROR_STOP on
COPY (SELECT id,nome FROM patio.categorias ORDER BY id) TO STDOUT;
COPY (SELECT id,nome,categoria,encode(arquivo,'hex'),
             to_jsonb(i) ? 'origem', to_jsonb(i) ->> 'origem'
      FROM patio.itens i ORDER BY id) TO STDOUT;
```

### Arquivo `db/diagnostico.sql`

```sql
SELECT datname, pg_size_pretty(pg_database_size(datname)) AS tamanho
FROM pg_database WHERE datname IN ('tarefas','catalogo');
SELECT datname,usename,state,wait_event_type,wait_event,count(*)
FROM pg_stat_activity GROUP BY 1,2,3,4,5;
SELECT pid, now()-query_start AS duracao,pg_blocking_pids(pid) AS bloqueadores
FROM pg_stat_activity WHERE state='active' AND pid<>pg_backend_pid();
SELECT relname,n_live_tup,n_dead_tup,last_autovacuum,last_autoanalyze
FROM pg_stat_user_tables WHERE schemaname='patio';
```

## O que o processo recebe

A trava do NuGet pertence à pasta da API. Compare o que a primeira fase da imagem compila com o que a segunda precisa receber para começar a atender.

### Arquivo `api/Patio.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
  </PropertyGroup>
  <ItemGroup><PackageReference Include="Npgsql" Version="10.0.4" /></ItemGroup>
</Project>
```

### Arquivo `api/packages.lock.json`

```json
{
  "version": 1,
  "dependencies": {
    "net10.0": {
      "Npgsql": {
        "type": "Direct",
        "requested": "[10.0.4, )",
        "resolved": "10.0.4",
        "contentHash": "m2VCpcU9MKD8lLxTn+YaNIRWd+Gz3y/9wIaM+2ifDF24xZ2Kvvjx4CDB2BIgobr1Gj6a/gsdmfz1sQ+kmd7liw=="
      }
    }
  }
}
```

### Arquivo `api/.dockerignore`

```text
bin
obj
.env*
.segredos
.pacotes
```

### Arquivo `api/Dockerfile`

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /src
COPY Patio.csproj packages.lock.json ./
RUN dotnet restore --locked-mode -p:NuGetAuditMode=all -warnaserror
COPY *.cs ./
RUN dotnet publish -c Release --no-restore -warnaserror -o /saida
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /saida .
ARG REVISAO=local
ENV REVISAO=$REVISAO
USER $APP_UID
ENTRYPOINT ["dotnet","Patio.dll"]
```

## Do pedido à decisão

Compare a seleção do módulo no início do programa com o nome usado para a conexão. O programa é o mesmo. Os dados que ele tem o direito de alterar dependem da instância. Procure também a verificação de saúde. Por que responder a uma URL não prova que foi possível salvar o anexo?

### Arquivo `api/Program.cs`

```csharp
using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Npgsql;

if (args is ["saude"])
{
    using var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
    var porta = Environment.GetEnvironmentVariable("PORTA") ?? "8080";
    using var r = await cliente.GetAsync($"http://127.0.0.1:{porta}/api/pronta");
    return r.IsSuccessStatusCode ? 0 : 1;
}

var b = WebApplication.CreateBuilder(args);
var nome = b.Configuration["APP"];
if (nome is not ("tarefas" or "catalogo")) throw new Exception("APP inválido");
var revisao = b.Configuration["REVISAO"] ?? "local";
b.Logging.SetMinimumLevel(LogLevel.Warning);
b.Logging.AddFilter("Patio", LogLevel.Information);
b.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 65536);
var conexao = new NpgsqlConnectionStringBuilder("GSS Encryption Mode=Disable")
{
    Host = b.Configuration["BANCO"] ?? "db", Database = nome, Username = "app_" + nome,
    ApplicationName = "patio-" + nome, MaxPoolSize = 8, Timeout = 3, CommandTimeout = 4,
    Password = File.ReadAllText("/run/secrets/senha").Trim()
};
b.Services.AddSingleton(_ => NpgsqlDataSource.Create(conexao.ConnectionString));
b.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.AllowDuplicateProperties = false;
    o.SerializerOptions.UnmappedMemberHandling =
        System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow;
});
var app = b.Build();
app.Urls.Add("http://0.0.0.0:" + (b.Configuration["PORTA"] ?? "8080"));
var opcoes = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
    ForwardLimit = 1
};
opcoes.KnownProxies.Add(IPAddress.Parse(b.Configuration["PROXY"] ?? throw new Exception("PROXY ausente")));
app.UseForwardedHeaders(opcoes);
var sinais = new Sinais();
app.Use(async (ctx, proximo) =>
{
    if (ctx.Request.Path == "/metricas") { await proximo(); return; }
    long inicio = Stopwatch.GetTimestamp();
    string id = Activity.Current?.TraceId.ToString() ?? ctx.TraceIdentifier;
    ctx.Response.Headers["X-Pedido"] = id;
    try { await proximo(); }
    catch (NpgsqlException) when (!ctx.Response.HasStarted)
    {
        ctx.Response.StatusCode = 503;
        app.Logger.LogWarning("Base indisponível {Pedido}", id);
    }
    finally
    {
        var duracao = Stopwatch.GetElapsedTime(inicio);
        sinais.Observar(duracao.TotalSeconds, ctx.Response.StatusCode);
        app.Logger.LogInformation("{Pedido} {App} {Metodo} {Status} {Ms}ms", id, nome,
            ctx.Request.Method, ctx.Response.StatusCode, (int)duracao.TotalMilliseconds);
    }
});

app.MapGet("/api/viva", () => Results.Ok(new { app = nome, revisao }));
app.MapGet("/api/pronta", async (NpgsqlDataSource db, HttpRequest req, CancellationToken ct) =>
{
    await using var cmd = db.CreateCommand("SELECT id FROM patio.itens LIMIT 1");
    await cmd.ExecuteScalarAsync(ct);
    return Results.Ok(new { app = nome, revisao, esquema = req.Scheme });
});
app.MapGet("/api/itens", async (NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var cmd = db.CreateCommand("""
        SELECT i.id, i.nome, c.nome, i.arquivo IS NOT NULL
        FROM patio.itens i JOIN patio.categorias c ON c.id=i.categoria
        ORDER BY i.id DESC LIMIT 100
        """);
    await using var r = await cmd.ExecuteReaderAsync(ct);
    var itens = new List<object>();
    while (await r.ReadAsync(ct))
        itens.Add(new { id=r.GetInt32(0), nome=r.GetString(1), categoria=r.GetString(2), anexo=r.GetBoolean(3) });
    return Results.Ok(new { app = nome, revisao, itens });
});
app.MapPost("/api/itens", async (Entrada e, NpgsqlDataSource db, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(e.Nome) || e.Nome.Length > 90 ||
        string.IsNullOrWhiteSpace(e.Categoria) || e.Categoria.Length > 40) return Results.BadRequest();
    await using var cmd = db.CreateCommand("""
        WITH c AS (
          INSERT INTO patio.categorias(nome) VALUES ($1)
          ON CONFLICT(nome) DO UPDATE SET nome=excluded.nome RETURNING id
        )
        INSERT INTO patio.itens(nome,categoria) SELECT $2,id FROM c RETURNING id
        """);
    cmd.Parameters.AddWithValue(e.Categoria.Trim());
    cmd.Parameters.AddWithValue(e.Nome.Trim());
    int id = (int)(await cmd.ExecuteScalarAsync(ct))!;
    return Results.Json(new { id }, statusCode:201);
});
app.MapPut("/api/itens/{id:int}/arquivo", async (int id, HttpRequest req, NpgsqlDataSource db, CancellationToken ct) =>
{
    if (req.ContentType != "application/octet-stream" || req.ContentLength is not (> 0 and <= 65536))
        return Results.BadRequest();
    using var dados = new MemoryStream();
    await req.Body.CopyToAsync(dados, ct);
    await using var cmd = db.CreateCommand("UPDATE patio.itens SET arquivo=$1 WHERE id=$2");
    cmd.Parameters.AddWithValue(dados.ToArray());
    cmd.Parameters.AddWithValue(id);
    return await cmd.ExecuteNonQueryAsync(ct) == 1 ? Results.NoContent() : Results.NotFound();
});
app.MapGet("/api/itens/{id:int}/arquivo", async (int id, NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var cmd = db.CreateCommand("SELECT arquivo FROM patio.itens WHERE id=$1");
    cmd.Parameters.AddWithValue(id);
    return await cmd.ExecuteScalarAsync(ct) is byte[] dados
        ? Results.File(dados, "application/octet-stream", "anexo.bin") : Results.NotFound();
});
app.MapGet("/metricas", async (NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var cmd = db.CreateCommand("""
        SELECT count(*) FROM pg_stat_activity
        WHERE datname=current_database() AND usename=current_user
        """);
    return Results.Text(sinais.Texto((long)(await cmd.ExecuteScalarAsync(ct))!), "text/plain; version=0.0.4");
});
await app.RunAsync();
return 0;

record Entrada(string? Nome, string? Categoria);
```

### Arquivo `api/Sinais.cs`

```csharp
using System.Globalization;
using System.Text;

sealed class Sinais
{
    private readonly double[] limites = [0.01, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5];
    private readonly long[] baldes = new long[8];
    private readonly long inicio = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    private readonly object trava = new();
    private long total, erros;
    private double soma;

    public void Observar(double segundos, int status)
    {
        lock (trava)
        {
            total++;
            if (status >= 500) erros++;
            soma += segundos;
            for (int i=0; i<limites.Length; i++)
                if (segundos <= limites[i]) baldes[i]++;
        }
    }

    public string Texto(long conexoes)
    {
        var padrao = CultureInfo.InvariantCulture;
        var s = new StringBuilder();
        lock (trava)
        {
            s.AppendLine("# TYPE patio_http_seconds histogram");
            for (int i=0; i<limites.Length; i++)
                s.AppendLine($"patio_http_seconds_bucket{{le=\"{limites[i].ToString(padrao)}\"}} {baldes[i]}");
            s.AppendLine($"patio_http_seconds_bucket{{le=\"+Inf\"}} {total}");
            s.AppendLine($"patio_http_seconds_count {total}");
            s.AppendLine($"patio_http_seconds_sum {soma.ToString(padrao)}");
            s.AppendLine("# TYPE patio_erros_total counter");
            s.AppendLine($"patio_erros_total {erros}");
        }
        s.AppendLine($"patio_inicio_seconds {inicio}");
        s.AppendLine($"patio_conexoes {conexoes}");
        return s.ToString();
    }
}
```

## Pare e confira

Desenhe o caminho mais curto que liga uma gravação ao banco. Marque onde ficaria a evidência de que ela aconteceu. Guarde esse desenho para comparar com o primeiro teste pelo navegador.

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20O%20que%20cabe%20na%20primeira%20m%C3%A1quina.md) · [Continuar em B · A tela que chega ao navegador](Montagem%20B%20-%20A%20tela%20que%20chega%20ao%20navegador.md)
