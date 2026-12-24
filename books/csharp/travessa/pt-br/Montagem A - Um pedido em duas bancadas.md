# Um pedido em duas bancadas

Dois atendentes recebem a mesma encomenda. Se cada um abrir a própria gaveta para conferir o número, ambos podem aceitar. Vamos começar pelo lugar que as duas bancadas consultam antes de confirmar.

Esta trilha reproduz o diretório de estudo. Salve as partes na ordem das páginas de montagem. Os blocos de arquivo são conteúdo para o editor. Termine as sete partes antes de retornar ao primeiro capítulo, pois o laboratório usa roteiros espalhados entre elas. Não envie a configuração a um provedor, não instale serviços no computador e não rode os arquivos SQL em um banco existente. O roteiro local vai preparar recursos descartáveis.

## O primeiro diretório

Use Bash, um editor e Docker com Compose para contêineres Linux. No Windows, use o Bash do WSL integrado ao Docker. A primeira construção precisa de internet. Parta de uma pasta nova, sem arquivos de outra edição. Se `mkdir` avisar que o nome já existe, escolha outro. Entre na pasta que acabou de criar.

```bash
mkdir travessa
cd travessa
docker version
docker compose version
```

Cada título **Arquivo** ou **Executável** dá o caminho a partir dessa pasta. Crie as subpastas no editor e salve apenas o bloco seguinte, sem as cercas de Markdown, em UTF-8 sem BOM, com fins de linha Unix (LF). Preserve pontos iniciais e maiúsculas. Termine a última linha com LF, salvo onde estiver indicado “sem quebra final”. Se o editor acrescentar uma quebra ao JSON, os bytes mudam, embora o conteúdo lido seja o mesmo. Os demais blocos desta montagem são comandos para o terminal.

## Antes do primeiro dado

Mantenha credenciais, cópias e medidas reais fora do diretório de estudo. Comece com os arquivos de exclusão e a licença do exemplo. A licença do código não altera os termos das bibliotecas obtidas durante a construção.

### Arquivo `.gitignore`

```text
.estado/
.env
**/bin/
**/obj/
**/.pacotes/
**/node_modules/
**/.tanstack/
**/.output/
**/routeTree.gen.ts
caderno/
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

Localize as credenciais distintas da aplicação e do processo que copia o banco. O segundo precisa ler mudanças para alimentar outra instância. Experimente explicar por que dar esse mesmo poder à aplicação aumentaria o efeito de um erro na API.

### Arquivo `db/inicio.sql`

```sql
\set ON_ERROR_STOP on
\set app `cat /run/lab/app`
\set copia `cat /run/lab/copia`
CREATE ROLE app_tarefas LOGIN CONNECTION LIMIT 12 PASSWORD :'app';
CREATE ROLE fluxo LOGIN REPLICATION PASSWORD :'copia';
CREATE DATABASE tarefas;
REVOKE ALL ON DATABASE tarefas FROM PUBLIC;
GRANT CONNECT ON DATABASE tarefas TO app_tarefas;
\connect tarefas
\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout='2s';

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
GRANT USAGE ON SCHEMA patio TO app_tarefas;
GRANT SELECT, INSERT, UPDATE(nome) ON patio.categorias TO app_tarefas;
GRANT SELECT, INSERT, UPDATE(arquivo) ON patio.itens TO app_tarefas;
COMMIT;
CREATE TABLE patio.recibos(chave varchar(80) PRIMARY KEY,id int NOT NULL REFERENCES patio.itens(id),nome text NOT NULL,categoria text NOT NULL);
GRANT SELECT, INSERT ON patio.recibos TO app_tarefas;
INSERT INTO patio.categorias(nome) VALUES ('Esmalte');
INSERT INTO patio.itens(nome,categoria) VALUES ('Pintar a travessa',1);
```

### Arquivo `db/expandir.sql`

```sql
\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout='2s';
ALTER TABLE patio.itens ADD COLUMN IF NOT EXISTS origem text NOT NULL DEFAULT 'ateliê';
DO $$
BEGIN
  IF NOT EXISTS (
    SELECT FROM information_schema.columns
    WHERE table_schema='patio' AND table_name='itens' AND column_name='origem'
      AND data_type='text' AND is_nullable='NO'
      AND column_default=(quote_literal('ateliê') || '::text')
  ) THEN
    RAISE EXCEPTION 'origem precisa ser text NOT NULL com valor padrão ateliê';
  END IF;
END $$;
COMMIT;
```

### Arquivo `db/hba.conf`

```text
local all all trust
host replication fluxo 127.0.0.1/32 scram-sha-256
host tarefas app_tarefas 127.0.0.1/32 scram-sha-256
```

### Executável `db/copiar`

```bash
#!/bin/sh
# Apenas destino novo, com o volume que pertence à cópia.
set -eu
test ! -e "$PGDATA" || test -z "$(ls -A "$PGDATA")"
test -n "$ORIGEM"
test -n "$PORTA"
test -n "$NO"
umask 077
mkdir -p "$PGDATA"
chown postgres:postgres /var/lib/postgresql/18 "$PGDATA"
chmod 700 "$PGDATA"
arq=/var/lib/postgresql/fluxo
printf '%s:%s:*:fluxo:%s\n' "$ORIGEM" "$PORTA" "$(cat /run/lab/copia)" > "$arq"
chown postgres:postgres "$arq"
chmod 600 "$arq"
gosu postgres pg_basebackup -w -D "$PGDATA" -R -X stream --checkpoint=fast \
  -d "host=$ORIGEM port=$PORTA user=fluxo passfile=$arq application_name=$NO"
test -s "$PGDATA/PG_VERSION"
test -f "$PGDATA/standby.signal"
```

### Arquivo `db/estado.sql`

```sql
SELECT pg_is_in_recovery(), pg_last_wal_receive_lsn(), pg_last_wal_replay_lsn();
SELECT application_name,state,sync_state,sent_lsn,write_lsn,flush_lsn,replay_lsn,
       pg_wal_lsn_diff(sent_lsn,replay_lsn) AS bytes_atras
FROM pg_stat_replication;
SELECT count(*),sum(size) AS bytes FROM pg_ls_waldir();
SELECT datname,usename,state,wait_event_type,count(*) FROM pg_stat_activity
GROUP BY 1,2,3,4;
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
  <ItemGroup><PackageReference Include="Npgsql" Version="10.0.4" />
    <PackageReference Include="Microsoft.Extensions.Caching.StackExchangeRedis" Version="10.0.16" />
    <PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" Version="1.22.0" />
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" Version="1.22.0" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.21.0" />
  </ItemGroup>
</Project>
```

### Arquivo `api/packages.lock.json` · sem quebra final

```json
{
  "version": 1,
  "dependencies": {
    "net10.0": {
      "Microsoft.Extensions.Caching.StackExchangeRedis": {
        "type": "Direct",
        "requested": "[10.0.16, )",
        "resolved": "10.0.16",
        "contentHash": "KY3L4qQzHSNPKbYnI1ui2ANeozs1LsNF7U7J35p69wj7SXOa7Nt7f2Ew5fnXD7fPboEzvREzQEir9BgiAIbYjA==",
        "dependencies": {
          "StackExchange.Redis": "2.7.27"
        }
      },
      "Npgsql": {
        "type": "Direct",
        "requested": "[10.0.4, )",
        "resolved": "10.0.4",
        "contentHash": "m2VCpcU9MKD8lLxTn+YaNIRWd+Gz3y/9wIaM+2ifDF24xZ2Kvvjx4CDB2BIgobr1Gj6a/gsdmfz1sQ+kmd7liw=="
      },
      "OpenTelemetry.Exporter.OpenTelemetryProtocol": {
        "type": "Direct",
        "requested": "[1.22.0, )",
        "resolved": "1.22.0",
        "contentHash": "sSj6QVRBSBfpMJXjJFJRJPr42YInUSXJz2jyFqTpVwM1EOdwOwxblFOoXqqyZYgyxd8FDwShhmarBbLeW1nyxw==",
        "dependencies": {
          "OpenTelemetry": "1.22.0"
        }
      },
      "OpenTelemetry.Extensions.Hosting": {
        "type": "Direct",
        "requested": "[1.22.0, )",
        "resolved": "1.22.0",
        "contentHash": "carHs4AXV6LbGN0R72tV3nEuwGCg5E4oxfPLbroijAF2CXq2+aXnmJG85/9sV78s3vW+Dc3x85zdwlQbJ9TWXg==",
        "dependencies": {
          "OpenTelemetry": "1.22.0"
        }
      },
      "OpenTelemetry.Instrumentation.AspNetCore": {
        "type": "Direct",
        "requested": "[1.21.0, )",
        "resolved": "1.21.0",
        "contentHash": "mHX+dOb0uGLGuVJxoKdYTsndz8pNg+Uxe7YqTp6IY3No9tmoLCiUjXf/fI82IrTRnF1PraVzU+VWymzLR1CmFw==",
        "dependencies": {
          "OpenTelemetry.Api.ProviderBuilderExtensions": "[1.21.0, 2.0.0)"
        }
      },
      "OpenTelemetry": {
        "type": "Transitive",
        "resolved": "1.22.0",
        "contentHash": "2If8d0CrCh4QP8xyYCt5vqP/fgtNB6aTAbT/nmsCO05YrP0WTMY1rSSE/BoQR52O3c7cwIPuTb85XQzvHrgtDw==",
        "dependencies": {
          "OpenTelemetry.Api.ProviderBuilderExtensions": "1.22.0"
        }
      },
      "OpenTelemetry.Api": {
        "type": "Transitive",
        "resolved": "1.22.0",
        "contentHash": "jwdJu1EkhXpWXtWGrCXR+/pfp0LgmDnuozKYBrf4qzq89ZMTcCLArMRV0AaNipOv418bSJPIxZlN7fNYNSMQVw==",
        "dependencies": {
          "System.Diagnostics.DiagnosticSource": "11.0.0"
        }
      },
      "OpenTelemetry.Api.ProviderBuilderExtensions": {
        "type": "Transitive",
        "resolved": "1.22.0",
        "contentHash": "pHPXlxF2+beanv9Nvt0YwxLxWNojQ22wiPnXFbd0MG3QyV8sw5V0TdiFdRySobaAu1X2i5m89+TMCx9zQ/EeVA==",
        "dependencies": {
          "OpenTelemetry.Api": "1.22.0"
        }
      },
      "Pipelines.Sockets.Unofficial": {
        "type": "Transitive",
        "resolved": "2.2.8",
        "contentHash": "zG2FApP5zxSx6OcdJQLbZDk2AVlN2BNQD6MorwIfV6gVj0RRxWPEp2LXAxqDGZqeNV1Zp0BNPcNaey/GXmTdvQ=="
      },
      "StackExchange.Redis": {
        "type": "Transitive",
        "resolved": "2.7.27",
        "contentHash": "Uqc2OQHglqj9/FfGQ6RkKFkZfHySfZlfmbCl+hc+u2I/IqunfelQ7QJi7ZhvAJxUtu80pildVX6NPLdDaUffOw==",
        "dependencies": {
          "Pipelines.Sockets.Unofficial": "2.2.8"
        }
      },
      "System.Diagnostics.DiagnosticSource": {
        "type": "Transitive",
        "resolved": "11.0.0",
        "contentHash": "+boRR9uSKiIPtFeRLGwO5xylhDF80xpwM+dmk5jgIqqeUKLbujGkGICMTKqQrBzKO6fIp8BU8DV6YZkQukqo3A=="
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

Em `Tarefas.cs` siga a chave de uma segunda tentativa até a resposta. Imagine que o cliente perdeu o primeiro retorno depois de o banco confirmar. O que permite devolver a mesma tarefa? Em `Sessoes.cs` procure o que outra bancada precisará ler quando o próximo pedido mudar de destino.

### Arquivo `api/Program.cs`

```csharp
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Security.Cryptography.X509Certificates;
using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Npgsql;

if (args is ["saude"])
{
    using var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
    var porta = Environment.GetEnvironmentVariable("PORTA") ?? "8080";
    using var r = await cliente.GetAsync($"http://{Environment.GetEnvironmentVariable("ESCUTA") ?? "127.0.0.1"}:{porta}/api/pronta");
    return r.IsSuccessStatusCode ? 0 : 1;
}

var b = WebApplication.CreateBuilder(args);
var no=b.Configuration["NO"] ?? "app01";
var nome = b.Configuration["APP"] ?? "tarefas";
if (nome is not ("tarefas" or "catalogo")) throw new Exception("APP inválido");
var revisao = b.Configuration["REVISAO"] ?? "local";
b.Logging.SetMinimumLevel(LogLevel.Warning);
b.Logging.AddFilter("Patio", LogLevel.Information);
b.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 65536);
var conexao = new NpgsqlConnectionStringBuilder("GSS Encryption Mode=Disable")
{
    Host = b.Configuration["BANCO"] ?? "127.0.0.1", Port=b.Configuration.GetValue("PGPORT",5432), Database = nome, Username = "app_" + nome,
    ApplicationName = "travessa-" + no, MaxPoolSize = 4, Timeout = 3, CommandTimeout = 4,
    Password = File.ReadAllText("/run/lab/app").Trim()
};
b.Services.AddSingleton(_ => NpgsqlDataSource.Create(conexao.ConnectionString));
var protetor=b.Services.AddDataProtection().SetApplicationName("Travessa");
if(b.Configuration["CHAVES"] is string pasta)
    protetor.PersistKeysToFileSystem(new DirectoryInfo(pasta)).ProtectKeysWithCertificate(
        X509CertificateLoader.LoadPkcs12FromFile("/run/lab/anel.pfx", ""));
else protetor.UseEphemeralDataProtectionProvider();
if(b.Configuration["REDIS"] is {Length: >0} redis)
    b.Services.AddStackExchangeRedisCache(o=>o.Configuration=redis+(File.Exists("/run/lab/cache") ? ",password="+File.ReadAllText("/run/lab/cache").Trim() : ""));
else b.Services.AddDistributedMemoryCache();
if(b.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] is {Length: >0})
    b.Services.AddOpenTelemetry().ConfigureResource(r=>r.AddService("travessa-"+no))
        .WithTracing(t=>t.AddAspNetCoreInstrumentation().AddSource("Npgsql").AddOtlpExporter());
var app = b.Build();
app.Urls.Add("http://" + (b.Configuration["ESCUTA"] ?? "127.0.0.1") + ":" + (b.Configuration["PORTA"] ?? "8080"));
var opcoes = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
    ForwardLimit = 1
};
foreach (var ip in (b.Configuration["PROXY"] ?? throw new Exception("PROXY ausente")).Split(','))
    opcoes.KnownProxies.Add(IPAddress.Parse(ip));
app.UseForwardedHeaders(opcoes);
var sinais = new Sinais();
app.Use(async (ctx, proximo) =>
{
    if (ctx.Request.Path == "/metricas") { await proximo(); return; }
    long inicio = Stopwatch.GetTimestamp();
    string id = Activity.Current?.TraceId.ToString() ?? ctx.TraceIdentifier;
    ctx.Response.Headers["X-Pedido"] = id;
    ctx.Response.Headers["X-No"] = no;
    try { await proximo(); }
    catch (NpgsqlException) when (!ctx.Response.HasStarted)
    {
        ctx.Response.StatusCode = 503;
        app.Logger.LogWarning("Base indisponível {Pedido}", id);
    }
    catch (Exception e) when (!ctx.Response.HasStarted && ctx.Request.Path == "/api/sessao"
        && e is StackExchange.Redis.RedisException or TimeoutException)
    {
        ctx.Response.StatusCode = 503;
        app.Logger.LogWarning("Cache indisponível {Pedido}", id);
    }
    finally
    {
        var duracao = Stopwatch.GetElapsedTime(inicio);
        sinais.Observar(duracao.TotalSeconds, ctx.Response.StatusCode);
        app.Logger.LogInformation("{Pedido} {App} {Metodo} {Status} {Ms}ms", id, no,
            ctx.Request.Method, ctx.Response.StatusCode, (int)duracao.TotalMilliseconds);
    }
});

app.MapGet("/api/viva", () => Results.Ok(new { app = nome, revisao }));
app.MapGet("/api/pronta", async (NpgsqlDataSource db, HttpRequest req, CancellationToken ct) =>
{
    if (revisao == "defeito") return Results.StatusCode(503);
    await using var cmd = db.CreateCommand("SELECT id FROM patio.itens LIMIT 1");
    await cmd.ExecuteScalarAsync(ct);
    return Results.Ok(new { app = nome, no, revisao, esquema = req.Scheme });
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
    return Results.Ok(new { app = nome, no, revisao, itens });
});
app.MapPost("/api/itens", Tarefas.Criar);
Sessoes.Mapear(app);
app.MapGet("/api/espera", async (NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var cmd=db.CreateCommand("SELECT pg_sleep(0.35)");
    await cmd.ExecuteNonQueryAsync(ct);
    return Results.Ok(new { no });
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
        WHERE datname=current_database() AND usename=current_user AND application_name=current_setting('application_name')
        """);
    return Results.Text(sinais.Texto((long)(await cmd.ExecuteScalarAsync(ct))!), "text/plain; version=0.0.4");
});
await app.RunAsync();
return 0;

record Entrada(string? Nome, string? Categoria);
```

### Arquivo `api/Sessoes.cs`

```csharp
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;
using System.Security.Cryptography;

// Visitante sintético. Não autentica contas reais.
static class Sessoes
{
    public static void Mapear(WebApplication app)
    {
        var selo = app.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("visita-v1");
        app.MapPost("/api/sessao", async (HttpContext ctx, IDistributedCache cache) =>
        {
            var id=Guid.NewGuid().ToString("N");
            await cache.SetStringAsync(id, "Bia", new DistributedCacheEntryOptions {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            });
            ctx.Response.Cookies.Append("oficina", selo.Protect(id), new CookieOptions {
                Secure=true, HttpOnly=true, SameSite=SameSiteMode.Strict, Path="/api", MaxAge=TimeSpan.FromMinutes(5)
            });
            return Results.NoContent();
        });
        app.MapGet("/api/sessao", async (HttpContext ctx, IDistributedCache cache) =>
        {
            string id;
            try { id=selo.Unprotect(ctx.Request.Cookies["oficina"]??""); }
            catch(Exception e) when(e is CryptographicException or FormatException)
            { return Results.Text("selo", statusCode:401); }
            return await cache.GetStringAsync(id) is string nome ? Results.Text(nome) :
                Results.Text("registro", statusCode:401);
        });
    }
}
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

### Arquivo `api/Tarefas.cs`

```csharp
using Npgsql;

static class Tarefas
{
    public static async Task<IResult> Criar(Entrada e, HttpContext http, NpgsqlDataSource db, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(e.Nome) || e.Nome.Length > 90 ||
            string.IsNullOrWhiteSpace(e.Categoria) || e.Categoria.Length > 40) return Results.BadRequest();
        var valores = http.Request.Headers["Idempotency-Key"];
        if (valores.Count > 1) return TypedResults.BadRequest();
        string chave = valores.ToString();
        if (valores.Count == 1 &&
            (string.IsNullOrWhiteSpace(chave) || chave.Length > 80 || chave.Contains(',')))
            return TypedResults.BadRequest();
        await using var c=await db.OpenConnectionAsync(ct);
        await using var tx=await c.BeginTransactionAsync(ct);
        if(chave.Length>0)
        {
            await using var trava=new NpgsqlCommand("SELECT pg_advisory_xact_lock(hashtextextended($1,0))",c,tx);
            trava.Parameters.AddWithValue(chave);
            await trava.ExecuteNonQueryAsync(ct);
            await using var anterior=new NpgsqlCommand("SELECT id,nome,categoria FROM patio.recibos WHERE chave=$1",c,tx);
            anterior.Parameters.AddWithValue(chave);
            await using var r=await anterior.ExecuteReaderAsync(ct);
            if(await r.ReadAsync(ct))
            {
                if(r.GetString(1)!=e.Nome.Trim() || r.GetString(2)!=e.Categoria.Trim()) return Results.Conflict();
                return Results.Ok(new {id=r.GetInt32(0)});
            }
        }
        await using var cmd = new NpgsqlCommand("""
            WITH c AS (
              INSERT INTO patio.categorias(nome) VALUES ($1)
              ON CONFLICT(nome) DO UPDATE SET nome=excluded.nome RETURNING id
            )
            INSERT INTO patio.itens(nome,categoria) SELECT $2,id FROM c RETURNING id
            """, c, tx);
        cmd.Parameters.AddWithValue(e.Categoria.Trim());
        cmd.Parameters.AddWithValue(e.Nome.Trim());
        int id = (int)(await cmd.ExecuteScalarAsync(ct))!;
        if(chave.Length>0)
        {
            await using var guardar=new NpgsqlCommand("INSERT INTO patio.recibos VALUES ($1,$2,$3,$4)",c,tx);
            guardar.Parameters.AddWithValue(chave);
            guardar.Parameters.AddWithValue(id);
            guardar.Parameters.AddWithValue(e.Nome.Trim());
            guardar.Parameters.AddWithValue(e.Categoria.Trim());
            await guardar.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        if(http.Request.Headers["X-Atrasar-Recibo"]=="sim") await Task.Delay(1200);
        return Results.Json(new { id }, statusCode:201);
    }
}
```

## Pare e confira

Desenhe o caminho mais curto que liga uma gravação ao banco. Marque onde ficaria a evidência de que ela aconteceu. Guarde esse desenho para comparar com o primeiro teste pelo navegador.

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20Uma%20oficina%20que%20cabe%20no%20descarte.md) · [Continuar em B · A tela que chega ao navegador](Montagem%20B%20-%20A%20tela%20que%20chega%20ao%20navegador.md)
