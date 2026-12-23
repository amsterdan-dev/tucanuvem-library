# 16. Saúde, publicação e operação

A equipe abre o balcão às oito. O processo já responde, mas o banco ainda está iniciando. A tela pode anunciar que a biblioteca está pronta para emprestar? Precisamos de duas perguntas diferentes para decidir se vale reiniciar o processo ou esperar a dependência.

## Mapa do capítulo

- Distinguir processo vivo de serviço pronto.
- Publicar a mesma API num container e conferir o comportamento.
- Planejar migrations, logs e configuração sem misturá-los ao domínio.

## Onde observar uma falha

O endpoint `/health/live` prova que o processo atende. Se o PostgreSQL cair, o processo pode continuar vivo e tentar se recuperar. A prontidão da API deve falhar enquanto não consegue consultar a base. Um orquestrador pode tirar temporariamente essa instância do tráfego. Reiniciar continuamente uma API saudável quando o banco caiu atrapalharia a recuperação.

A verificação a seguir faz duas consultas curtas. Ela confirma que o usuário do banco consegue executar consultas nas duas tabelas. A aplicação das migrations ainda é uma responsabilidade do deploy. Não execute uma consulta longa, uma mutação ou a sincronização de todo o catálogo num endpoint de saúde.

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

Em `src/Circula.Api/Program.cs`, acrescente os dois blocos abaixo nos pontos indicados. Insira o primeiro antes de `var app = builder.Build();` e deixe uma linha em branco entre o registro do serviço e a construção da aplicação.

```csharp
builder.Services.AddHealthChecks().AddCheck<DatabaseReadiness>(
    "database", timeout: TimeSpan.FromSeconds(3));
```

Insira o segundo imediatamente antes de `app.Run();`, sem linha em branco entre as rotas e essa chamada.

```csharp
app.MapHealthChecks("/health/ready").AllowAnonymous();
```

Agora torne a prontidão obrigatória no teste. Abra `scripts/integracao.sh` e, dentro do laço `for url in "$BASE" "$SECOND_BASE"; do`, insira o trecho abaixo imediatamente antes da linha que começa com `anonymous=`. Mantenha os quatro espaços iniciais.

**Prontidão no ensaio**

```bash
    # O primeiro acesso ao banco pode ficar pronto depois de /health/live.
    ready=$(curl -fsS --retry 8 --retry-delay 1 --retry-max-time 30 --max-time 15 \
        -o /dev/null -w '%{http_code}' "$url/health/ready")
    test "$ready" = 200
```

Ao iniciar, cada instância pode responder em `/health/live` enquanto ainda tenta acessar o banco. O ensaio dá um prazo para essa transição e exige `200` nas duas. Na máquina, repita `./m test integration`. Se a rota desaparecer, o teste deve falhar mesmo que o nome do arquivo da classe também mude.

Retome a bancada do capítulo 10. O projeto de integração tinha seu próprio banco. Na máquina, confirme que os dois serviços de estudo estão de pé.

```bash
# Máquina
docker compose up -d --wait dev postgres
docker compose exec dev bash
```

Dentro de A, mantenha a conexão que o Compose forneceu. Se o banco já estiver atualizado, o EF apenas confirma o histórico.

```bash
# dev A
dotnet tool restore
dotnet ef database update --project src/Circula.Infrastructure --startup-project src/Circula.Api
dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://0.0.0.0:5086
```

Mantenha o processo da API em A. Se você saiu de B ao encerrar o ensaio anterior, abra um segundo terminal na pasta `circula/` da máquina.

```bash
# Máquina, terminal B
docker compose exec dev bash
```

**Preveja a falha.** Se o processo perder a conexão, qual dessas duas chamadas ainda consegue responder sem abrir uma sessão SQL? No terminal B, repita o par antes de parar o banco, enquanto ele estiver parado e depois da recuperação.

```bash
# dev B
curl -i http://127.0.0.1:5086/health/live
curl -i http://127.0.0.1:5086/health/ready
```

**Primeiro, consiga uma leitura saudável.** A primeira conexão pode demorar. No nosso ensaio, mesmo com o banco em funcionamento, uma primeira consulta passou dos três segundos da verificação e deu `503`. Se você derrubar o banco agora, como saberá qual foi a causa do próximo `503`?

Em B, espere o primeiro `200` da prontidão com [tentativas limitadas do curl](https://curl.se/docs/manpage.html#--retry).

```bash
# dev B
curl -fsS --retry 8 --retry-connrefused --retry-delay 1 --retry-max-time 30 --max-time 15 -o /dev/null -w '%{http_code}\n' http://127.0.0.1:5086/health/ready
```

O programa pode tentar de novo até oito vezes se a conexão for recusada ou vier um `503`. Deixa um segundo entre as tentativas. O limite de 30 segundos vale para iniciar novas tentativas. Cada chamada pode durar até 15 segundos. A opção `-w` mostra o código da última resposta. Com `-fsS`, você ainda pode ver avisos de conexão recusada e de `503` antes do `200` final. Na primeira subida da imagem, observamos os dois avisos antes de a API ficar pronta. Se não chegar a `200`, pare aqui. Confira os logs em A, o nome do banco e a aplicação das migrations.

Quando as duas rotas estiverem respondendo `200`, pare só o serviço do PostgreSQL na máquina e repita em B o primeiro par de chamadas, sem tentar de novo automaticamente.

```bash
# Máquina
docker compose stop postgres
```

O processo atende em `/health/live` com `200`, mas `/health/ready` responde `503`. Recupere o banco na máquina.

```bash
# Máquina
docker compose up -d --wait postgres
```

Em B, repita a espera limitada e as duas consultas. A prontidão deve voltar a `200` sem reiniciar a API. Depois pare o servidor em A com Ctrl+C.

## Da saída do build à imagem

`dotnet publish` organiza os artefatos necessários para executar a aplicação. A imagem usa um SDK para gerar a saída e um runtime ASP.NET Core para executar. Essa é uma publicação dependente de framework. Fixamos as versões desta edição para o ensaio. Para incorporar correções, atualize as imagens base, reconstrua a imagem da API e repita os testes. O processo roda como usuário de aplicação e escuta na porta 8080.

**Arquivo `Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/ src/
RUN dotnet publish src/Circula.Api/Circula.Api.csproj -c Release -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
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
!src/**/
!src/**/*.csproj
!src/**/*.cs
!src/Circula.Api/appsettings.json
**/bin
**/obj
**/appsettings.Development.json
**/Properties/launchSettings.json
```

No capítulo 1 usamos uma imagem com o SDK e o código montado para editar. Agora vamos construir uma segunda imagem, com a aplicação já compilada. O arquivo na raiz controla essa publicação. O de `dev/` continua sendo o ambiente de estudo. Preveja qual deles precisaria ser reconstruído para servir uma mudança em `Program.cs`.

**Arquivo `compose.api.yaml`**

```yaml
services:
  api:
    build: .
    depends_on:
      postgres:
        condition: service_healthy
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ConnectionStrings__Circula: "Host=postgres;Database=circula;Username=circula;Password=circula_local"
      Auth__Authority: https://issuer.invalid
      Auth__Audience: circula
      Logging__LogLevel__Microsoft.AspNetCore.Hosting.Diagnostics: Information
    ports:
      - "127.0.0.1:${CIRCULA_RELEASE_PORT:-5088}:8080"
```

O segundo arquivo adiciona `api` à rede da bancada. O Compose mantém o banco existente. Na máquina, construa a imagem local. O comando não envia a imagem a um registro.

```bash
# Máquina
docker compose -f compose.yaml -f compose.api.yaml up -d --build api
```

O nome `issuer.invalid` é um marcador para testar inicialização, saúde e rejeição de acesso anônimo. Ele não emite tokens. Para validar identidades, use o ensaio HTTPS do capítulo 14. Em um ambiente compartilhado, configure o emissor e a audiência corretos e use o gerenciador de segredos da plataforma.

Em `dev`, o nome do serviço e a porta interna formam `http://api:8080`. No navegador do computador, a porta publicada é `http://127.0.0.1:5088`. Você pode mudar só essa última com `CIRCULA_RELEASE_PORT` no `.env`. Use `curl` de dentro de `dev` para confirmar as três respostas.

```bash
# dev B
curl -fsS --retry 8 --retry-connrefused --retry-delay 1 --retry-max-time 30 --max-time 15 -o /dev/null -w '%{http_code}\n' http://api:8080/health/live
curl -fsS --retry 8 --retry-connrefused --retry-delay 1 --retry-max-time 30 --max-time 15 -o /dev/null -w '%{http_code}\n' http://api:8080/health/ready
curl -i http://api:8080/books
```

Espere `200`, `200` e `401`. Para conferir operações protegidas com identidade real em ambiente de homologação, apresente um token destinado à API, teste uma identidade só de leitura e outra com role de escrita. Em produção o documento OpenAPI continua fora das rotas mapeadas.

## Como colocar uma mudança em serviço

Os passos abaixo descrevem uma entrega para a equipe. Neste laboratório, execute apenas o ensaio local do script SQL nos blocos a seguir.

1. Rode testes de domínio e aplicação, e ensaie o smoke test em um PostgreSQL vazio.
2. Gere e revise o script SQL da migration. Aplique com uma credencial reservada à mudança de schema. O usuário de runtime precisa das permissões das operações que a API realiza.
3. Publique a imagem, verifique a prontidão e faça as chamadas de leitura, escrita e devolução com credenciais de homologação.
4. Observe erros e latência antes de concluir o deploy. Ao alterar schema enquanto versões coexistem, faça uma mudança expansiva primeiro, migre o tráfego e só depois retire campos antigos.

```bash
# dev A
ASPNETCORE_ENVIRONMENT=Development dotnet ef migrations script --idempotent \
  --project src/Circula.Infrastructure --startup-project src/Circula.Api \
  --output circula-migrate.sql
```

Para ensaiar também a **aplicação** do SQL, crie um banco descartável dentro da instância local. Use um nome livre, como `circula_migration_check`. Se o `createdb` indicar que esse nome já está em uso, escolha outro e substitua nas chamadas seguintes antes de continuar.

```bash
# Máquina
(
set -e
docker compose exec -T postgres createdb -U circula circula_migration_check < /dev/null
for rodada in 1 2; do
  docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula \
    -d circula_migration_check < circula-migrate.sql
done
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula \
  -d circula_migration_check -c 'SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY "MigrationId"' < /dev/null
docker compose exec -T postgres dropdb -U circula circula_migration_check < /dev/null
)
```

Os parênteses e `set -e` interrompem só o bloco se um comando falhar. Assim, se o nome já existir, nenhum SQL ou `dropdb` será executado nele. Se uma aplicação falhar depois da criação, investigue a cópia do ensaio antes de removê-la.

O histórico deve ter exatamente duas linhas, uma para `InitialCreate` e outra para `IndexLoansByBorrowedAt`. O redirecionamento `<` envia o SQL ao `psql` dentro do container. A segunda rodada lê o histórico e pula as operações já aplicadas. O banco de desenvolvimento principal fica separado desse ensaio.

Idempotência no script significa aplicar de acordo com o histórico de migrations, não recuperar de qualquer mudança manual no schema. Revise o script e ensaie antes de aplicá-lo. A geração do script configura o host em Development dentro de `dev`. Isso não altera o ambiente de publicação.

Os logs do ASP.NET Core já mostram eventos de roteamento e status. Use categorias e níveis para preservar os sinais relevantes. Um log estruturado guarda campos como identificador da requisição, operação e duração, permitindo buscar as requisições afetadas por um erro. Exporte métricas que respondam perguntas da operação, por exemplo distribuição de latência, taxa de respostas 5xx e conflitos de retirada. Tokens, strings de conexão e códigos de leitores ficam fora dos logs. Traces distribuídos ganham valor quando a investigação precisar seguir a mesma requisição entre componentes e serviços. O .NET expõe `Activity` e `Meter`, e OpenTelemetry pode exportar esses sinais quando houver um coletor escolhido.

## Siga uma requisição pelos logs

Na máquina, acompanhe os logs do serviço publicado localmente. Em `dev`, chame a prontidão e o catálogo sem token.

```bash
# Máquina
docker compose -f compose.yaml -f compose.api.yaml logs --follow api
```

```bash
# dev B
curl -i http://api:8080/health/ready
curl -i http://api:8080/books
```

Compare os status `200` e `401` com as chamadas que você acabou de fazer. A primeira passa pelo health check, que consulta o banco. A segunda é barrada na autenticação antes do caso de uso. O arquivo `compose.api.yaml` ativou o nível `Information` para `Microsoft.AspNetCore.Hosting.Diagnostics`. Esse ajuste afeta só a categoria que registra o início e o fim das requisições. Provocar uma falha de prontidão com o banco parado também permite relacionar o código `503` às mensagens do health check.

Use Ctrl+C para parar de acompanhar os logs e remova apenas a API publicada localmente. Mantenha `dev` para o apêndice. Ao concluir o livro, `docker compose down` na máquina encerra os demais serviços e mantém os volumes de estudo.

```bash
# Máquina
docker compose -f compose.yaml -f compose.api.yaml rm -fs api
```

## Qual API escreveu o log?

Para repetir esta inspeção, primeiro confira o conjunto de serviços na máquina.

```bash
# Máquina
docker compose -f compose.yaml -f compose.api.yaml config --services
```

A lista inclui `api`. A aplicação é o processo principal desse serviço, por isso os logs agora aparecem no Compose. Assim como fizemos com o emissor, fixe os arquivos e mantenha livre a operação.

**Acrescente em `m`**

```sh
    image)  docker compose -f compose.yaml -f compose.api.yaml "$@" ;;
```

**Ajuda de `m`**

```text
  image [argumentos]      Usar o Compose com a imagem da API
```

Compare a lista com `./m image config --services`. Na próxima rodada, `./m image up -d --build api` inicia a imagem e `./m image logs --follow api` acompanha as requisições. Encerre a leitura com Ctrl+C e remova o serviço com `./m image rm -fs api`. A API de `./m run` usa o SDK em `dev` e escreve diretamente no terminal que a iniciou.

[Health checks do ASP.NET Core](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0) · [Aplicar migrations em produção](https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying) · [Imagens oficiais do .NET](https://learn.microsoft.com/dotnet/core/docker/container-images)
