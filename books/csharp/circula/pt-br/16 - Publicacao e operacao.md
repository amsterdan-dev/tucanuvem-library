# 16. Saúde, publicação e operação

## Mapa do capítulo

- Distinguir processo vivo de serviço pronto.
- Publicar a mesma API num container e conferir o comportamento.
- Planejar migrations, logs e configuração sem misturá-los ao domínio.

## Onde observar uma falha

O endpoint `/health/live` prova que o processo atende. Se o PostgreSQL cair, o processo pode continuar vivo e tentar se recuperar. A prontidão da API deve falhar enquanto não consegue consultar a base. Um orquestrador pode tirar temporariamente essa instância do tráfego. Reiniciar continuamente uma API saudável quando o banco caiu atrapalharia a recuperação.

A verificação a seguir guarda pouco trabalho. Ela confirma que o usuário do banco consegue executar consultas nas duas tabelas. A aplicação das migrations ainda é uma responsabilidade do deploy. Não execute uma consulta longa, uma mutação ou a sincronização de todo o catálogo num endpoint de saúde.

**Arquivo `src/Circula.Api/DatabaseReadiness.cs`**

```csharp
using Circula.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Circula.Api;

public sealed class DatabaseReadiness(CirculaDb db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken)
    {
        await db.Books.AnyAsync(cancellationToken);
        await db.Loans.AnyAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
```

Em `src/Circula.Api/Program.cs`, acrescente os dois blocos abaixo nos pontos indicados. O primeiro vem antes de `var app = builder.Build();`.

```csharp
builder.Services.AddHealthChecks().AddCheck<DatabaseReadiness>(
    "database", timeout: TimeSpan.FromSeconds(3));
```

O segundo vem imediatamente antes de `app.Run();`.

```csharp
app.MapHealthChecks("/health/ready").AllowAnonymous();
```

Rode a API e consulte os dois endpoints. Com o banco disponível, ambos respondem `200`. Ao parar apenas o banco de laboratório com `docker compose stop postgres`, o readiness responde `503`, enquanto o liveness continua `200`. Suba o banco com `docker compose up -d --wait` e confirme que o readiness volta sem reiniciar o processo Web.

## Da saída do build à imagem

`dotnet publish` organiza os artefatos necessários para executar a aplicação. A imagem usa um SDK para gerar a saída e um runtime ASP.NET Core para executar. Essa é uma publicação dependente de framework. O runtime fica na imagem e recebe as atualizações daquela linha. O processo roda como usuário de aplicação e escuta na porta 8080.

**Arquivo `Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /work
COPY global.json .
COPY src/ src/
RUN dotnet publish src/Circula.Api/Circula.Api.csproj -c Release -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Circula.Api.dll"]
```

**Arquivo `.dockerignore`**

```text
**
!global.json
!src/
!src/**
**/bin
**/obj
**/appsettings.Development.json
**/Properties/launchSettings.json
```

Com a pasta de trabalho chamada `circula`, o Compose usa por padrão a rede `circula_default`. Se você escolheu outro nome de projeto com `-p`, use o prefixo correspondente ao da sua rede. Pare o servidor host da porta 5086 antes de rodar o container nessa porta.

```bash
docker build -t circula:local .
docker run --rm --name circula-api --network circula_default \
  -p 127.0.0.1:5086:8080 \
  -e 'ConnectionStrings__Circula=Host=postgres;Database=circula;Username=circula;Password=circula_local' \
  -e 'Auth__Authority=https://issuer.invalid' \
  -e 'Auth__Audience=circula' circula:local
```

`issuer.invalid` é um placeholder para verificar a inicialização e os endpoints anônimos do container local. Em um ambiente de uso real, configure o emissor HTTPS, a audiência que ele entrega e, se necessário, o nome da claim de role. Use o gestor de segredos da plataforma para a string de conexão. O DNS `postgres` vem da rede do Compose. Dentro do container, `127.0.0.1` apontaria para o próprio container da API.

```bash
curl -i http://127.0.0.1:5086/health/live
curl -i http://127.0.0.1:5086/health/ready
curl -i http://127.0.0.1:5086/books
```

Espere `200`, `200` e `401`. Para conferir operações protegidas com identidade real em ambiente de homologação, apresente um token destinado à API, teste uma identidade só de leitura e outra com role de escrita. Em produção o documento OpenAPI continua fora das rotas mapeadas.

## Como colocar uma mudança em serviço

1. Rode testes de domínio e aplicação, e ensaie o smoke test em um PostgreSQL vazio.
2. Gere e revise o script SQL da migration. Aplique com uma credencial reservada à mudança de schema. O usuário de runtime precisa das permissões das operações que a API realiza.
3. Publique a imagem, verifique a prontidão e faça as chamadas de leitura, escrita e devolução com credenciais de homologação.
4. Observe erros e latência antes de concluir o deploy. Ao alterar schema enquanto versões coexistem, faça uma mudança expansiva primeiro, migre o tráfego e só depois retire campos antigos.

```bash
ASPNETCORE_ENVIRONMENT=Development dotnet ef migrations script --idempotent \
  --project src/Circula.Infrastructure --startup-project src/Circula.Api \
  --output circula-migrate.sql
```

Para ensaiar também a **aplicação** do SQL, crie um banco descartável dentro da instância local. Use um nome livre, como `circula_migration_check`. Se o `createdb` indicar que esse nome já está em uso, escolha outro e substitua nas chamadas seguintes antes de continuar.

```bash
docker compose exec -T postgres createdb -U circula circula_migration_check < /dev/null
for rodada in 1 2; do
  docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula \
    -d circula_migration_check < circula-migrate.sql || break
done
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula \
  -d circula_migration_check -c 'SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY "MigrationId"' < /dev/null
docker compose exec -T postgres dropdb -U circula circula_migration_check < /dev/null
```

O histórico deve ter exatamente duas linhas, uma para `InitialCreate` e outra para `IndexLoansByBorrowedAt`. O redirecionamento `<` envia o SQL ao `psql` dentro do container. A segunda rodada lê o histórico e pula as operações já aplicadas. O banco de desenvolvimento principal fica separado desse ensaio.

Idempotência no script significa aplicar de acordo com o histórico de migrations, não recuperar de qualquer mudança manual no schema. Revise o script e ensaie antes de aplicá-lo. A geração do script configura o host em Development no seu terminal. Isso não altera o ambiente de publicação.

Os logs do ASP.NET Core já mostram eventos de roteamento e status. Use categorias e níveis para preservar os sinais relevantes. Um log estruturado guarda campos como identificador da requisição, operação e duração, permitindo buscar as requisições afetadas por um erro. Exporte métricas que respondam perguntas da operação, por exemplo distribuição de latência, taxa de respostas 5xx e conflitos de retirada. Tokens, strings de conexão e códigos de leitores ficam fora dos logs. Traces distribuídos ganham valor quando a investigação precisar seguir a mesma requisição entre componentes e serviços. O .NET expõe `Activity` e `Meter`, e OpenTelemetry pode exportar esses sinais quando houver um coletor escolhido.

## Siga uma requisição pelos logs

Com o container da API em execução, abra um terminal para observar os logs. Em outro, chame a prontidão e o catálogo sem token.

```bash
docker logs --follow circula-api
```

```bash
curl -i http://127.0.0.1:5086/health/ready
curl -i http://127.0.0.1:5086/books
```

Compare os status `200` e `401` com as chamadas que você acabou de fazer. A primeira passa pelo health check, que consulta o banco. A segunda é barrada na autenticação antes do caso de uso. Se o nível padrão do template ocultar requisições do framework, recrie o container acrescentando `-e 'Logging__LogLevel__Microsoft.AspNetCore.Hosting.Diagnostics=Information'` antes do nome da imagem no comando `docker run`. Esse ajuste afeta só a categoria que registra o início e o fim das requisições. Provocar uma falha de prontidão com o banco parado também permite relacionar o código `503` às mensagens do health check.

Encerre os processos locais com Ctrl+C. `docker compose down` encerra o banco do laboratório e mantém seu volume para a próxima sessão.

[Health checks do ASP.NET Core](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0) · [Aplicar migrations em produção](https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying) · [Imagens oficiais do .NET](https://learn.microsoft.com/dotnet/core/docker/container-images)
