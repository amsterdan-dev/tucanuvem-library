# 14. Autenticação, autorização e OpenAPI

## Mapa do capítulo

- Fazer o host validar JWT e exigir permissões nas operações de escrita.
- Usar o SDK para emitir tokens apenas no laboratório.
- Entender o papel de um emissor de identidade e documentar a API com OpenAPI.

## Quem é o cliente e o que ele pode fazer?

A API deve saber se a credencial é válida e depois se autoriza a operação. **Autenticação** cria uma identidade a partir de credenciais validadas. **Autorização** usa essa identidade para decidir acesso. Um leitor autenticado pode consultar o catálogo e recibos no ambiente desta biblioteca. A função `librarian` permite cadastrar exemplares, emprestar e devolver. O código de membro no pedido identifica quem retirou a cópia. Ele não é a identidade do operador que está fazendo a chamada.

No laboratório, `dotnet user-jwts` emite tokens assinados com uma chave local e configura emissor e audiência de desenvolvimento para o projeto. Em produção, receberemos tokens de um emissor autorizado via OIDC e validaremos assinatura, emissor, audiência e validade no middleware. A aplicação não publica um endpoint que assina tokens. Use HTTPS para proteger o token em trânsito e trate o header `Authorization` como credencial. A role aceita depende do contrato com o emissor. Aqui produção espera a claim individual ou em array configurada em `Auth:RoleClaim`, com valor padrão `role`.

O pacote JWT traz dependências transitivas. Fixamos `Microsoft.Bcl.Cryptography` em `10.0.16` para garantir que o restore selecione um patch com a correção publicada em dezembro de 2026. Use `dotnet list package --vulnerable --include-transitive` para verificar o grafo restaurado depois de futuras atualizações. [Aviso oficial de segurança](https://github.com/advisories/GHSA-jhxf-6qff-p2jg)

```bash
dotnet add src/Circula.Api package Microsoft.Bcl.Cryptography --version 10.0.16
dotnet add src/Circula.Api package Microsoft.AspNetCore.Authentication.JwtBearer --version 10.0.16
dotnet add src/Circula.Api package Microsoft.AspNetCore.OpenApi --version 10.0.16
```

**Arquivo `src/Circula.Api/Program.cs`**

```csharp
using Circula.Api;
using Circula.Application.Catalog;
using Circula.Application.Circulation;
using Circula.Infrastructure;
using Circula.Infrastructure.Catalog;
using Circula.Infrastructure.Circulation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var development = builder.Environment.IsDevelopment();
var connection = builder.Configuration.GetConnectionString("Circula")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Circula.");

var authority = builder.Configuration["Auth:Authority"];
var audience = builder.Configuration["Auth:Audience"];
if (!development && (!Uri.TryCreate(authority, UriKind.Absolute, out var issuer) ||
    issuer.Scheme != Uri.UriSchemeHttps || string.IsNullOrWhiteSpace(audience)))
{
    throw new InvalidOperationException("Configure Auth:Authority HTTPS e Auth:Audience.");
}

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<CirculaDb>(options => options.UseNpgsql(connection));
builder.Services.AddScoped<IBookStore, PostgresBookStore>();
builder.Services.AddScoped<ILoanStore, PostgresLoanStore>();
builder.Services.AddScoped<CatalogUseCases>();
builder.Services.AddScoped<CirculationUseCases>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        if (!development)
        {
            options.Authority = authority;
            options.Audience = audience;
            options.MapInboundClaims = false;
            options.TokenValidationParameters.RoleClaimType = builder.Configuration["Auth:RoleClaim"] ?? "role";
        }
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("circulation-write", policy => policy.RequireRole("librarian"));

if (development)
{
    builder.Services.AddOpenApi(options =>
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            };
            return Task.CompletedTask;
        });
        options.AddOperationTransformer((operation, context, _) =>
        {
            var metadata = context.Description.ActionDescriptor.EndpointMetadata;
            if (metadata.OfType<IAllowAnonymous>().Any() ||
                !metadata.OfType<IAuthorizeData>().Any())
            {
                return Task.CompletedTask;
            }

            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            });

            operation.Responses ??= new OpenApiResponses();
            operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Credencial ausente ou inválida." });
            if (metadata.OfType<IAuthorizeData>().Any(item => item.Policy == "circulation-write"))
            {
                operation.Responses.TryAdd("403", new OpenApiResponse { Description = "A role librarian é necessária." });
            }

            return Task.CompletedTask;
        });
    });
}

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
if (development)
    app.MapOpenApi().RequireAuthorization();
app.MapCatalog(secure: true);
app.MapGet("/health/live", () => TypedResults.Ok(new { status = "alive" })).AllowAnonymous();
app.Run();
```

O middleware de autenticação roda antes do de autorização. Os dois grupos de rotas exigem identidade, e os três comandos de escrita exigem a policy. Sem identidade válida, o cliente vê `401` e pode ler `WWW-Authenticate` para identificar o esquema. Com identidade válida e sem a role exigida, recebe `403`. As condições de titularidade por recurso, quando necessárias, devem ser avaliadas com o recurso carregado. Uma role de escrita por si só descreve apenas o acesso ao conjunto de operações.

## Siga uma chamada protegida

1. O cliente solicita um *access token* ao emissor. Um cliente de usuário pode levar a pessoa à tela de login do provedor. Para comunicação entre aplicações, o cliente usa sua própria identidade. O Circula só participa quando chega um pedido ao seu endpoint.
2. O cliente envia `Authorization: Bearer <token>`. O middleware consulta a configuração pública do emissor e as chaves públicas anunciadas por ele para validar a assinatura.
3. O middleware valida a credencial e constrói a identidade. Entre os dados avaliados estão emissor, audiência e validade. A audiência identifica a API destinatária.
4. A policy usa essa identidade. Leituras pedem uma identidade válida. Escritas também exigem a role `librarian`. Com a permissão aprovada, a requisição chega ao caso de uso e ainda pode encontrar o exemplar ocupado.

OIDC descreve a autenticação do usuário e a descoberta do provedor. OAuth define como o cliente obtém um *access token* para chamar a API. Um *ID token* é destinado ao cliente que fez o login e responde sobre a identidade autenticada. Para chamar o Circula, envie um *access token* destinado à API. [Autenticação JWT no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0)

## Gere credenciais locais e confira

Use Bash e também instale `curl` e `jq` para os testes. Os dois tokens têm a mesma audiência da API de desenvolvimento. Ao rodar cada comando em um terminal novo, exporte também a string de conexão do capítulo 11 onde for iniciar a API.

```bash
export READ_TOKEN="$(dotnet user-jwts create --project src/Circula.Api --name reader --audience circula-local --output token)"
export WRITE_TOKEN="$(dotnet user-jwts create --project src/Circula.Api --name librarian --role librarian --audience circula-local --output token)"
export ASPNETCORE_ENVIRONMENT=Development
```

Inicie o servidor em um terminal com `ASPNETCORE_ENVIRONMENT=Development` e a string de conexão configurados.

```bash
dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://127.0.0.1:5086
```

No terminal onde os tokens estão presentes, rode as chamadas abaixo. A primeira deve retornar `401`, a segunda `403`, a terceira `201` e a última deve imprimir `true`, confirmando o esquema, as respostas de autorização e o acesso anônimo à verificação de saúde.

```bash
BASE=http://127.0.0.1:5086
curl -i "$BASE/books"
curl -i -w '\n' -X POST "$BASE/books" -H "Authorization: Bearer $READ_TOKEN" -H 'Content-Type: application/json' -d '{"title":"Um livro"}'
curl -i -w '\n' -X POST "$BASE/books" -H "Authorization: Bearer $WRITE_TOKEN" -H 'Content-Type: application/json' -d '{"title":"Um livro"}'
curl -fsS "$BASE/openapi/v1.json" -H "Authorization: Bearer $READ_TOKEN" | jq -e '
  .components.securitySchemes.Bearer.scheme == "bearer"
  and (.paths["/books"].post.security | any(has("Bearer")))
  and (.paths["/books"].post.responses | has("401") and has("403"))
  and (.paths["/health/live"].get.security == null)
'
```

OpenAPI descreve métodos, caminhos e representações em um documento que outras ferramentas conseguem ler. O JSON está disponível apenas no ambiente `Development` para este projeto. A documentação produzida pelo framework parte dos metadados dos handlers e deve ser conferida ao mudar o contrato. As verificações HTTP ainda definem se o servidor cumpre o que descreve.

Os transformers publicam o esquema Bearer e descrevem `401` e `403`. Eles leem a metadata dos endpoints para deixar a verificação de saúde anônima no contrato. As policies aplicam as permissões em runtime. [Personalizar OpenAPI](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/customize-openapi?view=aspnetcore-10.0)

## Laboratório com Keycloak

Vamos obter tokens de duas aplicações registradas em um emissor real. Uma só lê e outra pode escrever. Usamos o fluxo *Client Credentials* para autenticar as aplicações pelo terminal. Quando a identidade pertence a uma pessoa, o cliente pode usar Authorization Code com PKCE e encaminhar o usuário ao login do provedor. Aqui o objetivo é entender o caminho entre emissão e validação do token.

**Arquivo `laboratorio/keycloak/circula-realm.json`**

```json
{
  "realm": "circula",
  "enabled": true,
  "clients": [
    {
      "clientId": "circula-reader",
      "enabled": true,
      "publicClient": false,
      "clientAuthenticatorType": "client-secret",
      "secret": "circula-reader-lab",
      "serviceAccountsEnabled": true,
      "directAccessGrantsEnabled": false,
      "standardFlowEnabled": false,
      "fullScopeAllowed": true,
      "protocolMappers": [
        {
          "name": "audiencia-circula",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-audience-mapper",
          "config": {
            "included.custom.audience": "circula",
            "access.token.claim": "true",
            "id.token.claim": "false"
          }
        }
      ]
    },
    {
      "clientId": "circula-writer",
      "enabled": true,
      "publicClient": false,
      "clientAuthenticatorType": "client-secret",
      "secret": "circula-writer-lab",
      "serviceAccountsEnabled": true,
      "directAccessGrantsEnabled": false,
      "standardFlowEnabled": false,
      "fullScopeAllowed": true,
      "protocolMappers": [
        {
          "name": "audiencia-circula",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-audience-mapper",
          "config": {
            "included.custom.audience": "circula",
            "access.token.claim": "true",
            "id.token.claim": "false"
          }
        },
        {
          "name": "papel-circula",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-hardcoded-claim-mapper",
          "config": {
            "claim.name": "role",
            "claim.value": "librarian",
            "jsonType.label": "String",
            "access.token.claim": "true",
            "id.token.claim": "false"
          }
        }
      ]
    }
  ]
}
```

Os dois clientes recebem a audiência `circula`. O mapper de escrita inclui `role=librarian` apenas no access token do segundo cliente. Os segredos foram escolhidos para este emissor isolado, na máquina local. Em ambiente compartilhado, guarde segredos em um gerenciador e atribua as permissões conforme a política da organização.

Em Linux ou WSL, com Docker, OpenSSL, curl e jq, crie um certificado temporário. Os arquivos ficam em diretório privado, com leitura do arquivo da chave permitida ao processo do container via bind mount. O host expõe somente a porta HTTPS na interface local.

```bash
KEYCLOAK_LAB=$(mktemp -d)
openssl req -x509 -nodes -newkey rsa:3072 -sha256 -days 2 \
  -subj '/CN=localhost' -addext 'subjectAltName=DNS:localhost' \
  -keyout "$KEYCLOAK_LAB/localhost.key" -out "$KEYCLOAK_LAB/localhost.crt"
chmod a+r "$KEYCLOAK_LAB/localhost.key"
docker run --rm --detach --name circula-issuer \
  -p 127.0.0.1:58443:8443 \
  --mount "type=bind,src=$PWD/laboratorio/keycloak/circula-realm.json,dst=/opt/keycloak/data/import/circula-realm.json,readonly" \
  --mount "type=bind,src=$KEYCLOAK_LAB/localhost.crt,dst=/run/circula/localhost.crt,readonly" \
  --mount "type=bind,src=$KEYCLOAK_LAB/localhost.key,dst=/run/circula/localhost.key,readonly" \
  quay.io/keycloak/keycloak:26.8.2 start-dev --import-realm \
  --hostname=https://localhost:58443 \
  --https-certificate-file=/run/circula/localhost.crt \
  --https-certificate-key-file=/run/circula/localhost.key
```

Na inicialização, use `docker logs circula-issuer` para acompanhar a importação. Espere o discovery responder e confira se o `issuer` anunciado é o que vamos configurar na API.

```bash
ISSUER=https://localhost:58443/realms/circula
curl -fsS --cacert "$KEYCLOAK_LAB/localhost.crt" \
  "$ISSUER/.well-known/openid-configuration" | jq -e --arg issuer "$ISSUER" '.issuer == $issuer'

read_token=$(curl -fsS --cacert "$KEYCLOAK_LAB/localhost.crt" \
  --user circula-reader:circula-reader-lab -d grant_type=client_credentials \
  "$ISSUER/protocol/openid-connect/token" | jq -er '.access_token')
write_token=$(curl -fsS --cacert "$KEYCLOAK_LAB/localhost.crt" \
  --user circula-writer:circula-writer-lab -d grant_type=client_credentials \
  "$ISSUER/protocol/openid-connect/token" | jq -er '.access_token')
printf '%s/localhost.crt\n' "$KEYCLOAK_LAB"
```

Pare a API anterior. Em outro terminal, mantenha a string de conexão do capítulo 11 e substitua `CAMINHO_DO_CERTIFICADO` pelo caminho impresso. Em Linux, `SSL_CERT_FILE` permite confiar nesse certificado para o processo do exercício. A API escuta HTTP só no loopback do laboratório. Em homologação e produção, sirva a API por HTTPS com certificado confiável.

```bash
ASPNETCORE_ENVIRONMENT=Production \
Auth__Authority=https://localhost:58443/realms/circula \
Auth__Audience=circula \
SSL_CERT_FILE=CAMINHO_DO_CERTIFICADO \
dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://127.0.0.1:5086
```

No terminal dos tokens, confronte as permissões.

```bash
curl -i -H "Authorization: Bearer $read_token" http://127.0.0.1:5086/books
curl -i -H "Authorization: Bearer $read_token" -H 'Content-Type: application/json' \
  -d '{"title":"Catálogo do laboratório"}' http://127.0.0.1:5086/books
curl -i -H "Authorization: Bearer $write_token" -H 'Content-Type: application/json' \
  -d '{"title":"Catálogo do laboratório"}' http://127.0.0.1:5086/books
```

Espere `200`, `403` e `201`. Para observar a validação de audiência, reinicie a API com `Auth__Audience=outra-api`. A leitura com o mesmo token deve receber `401` antes da avaliação da role. Encerre a API e limpe o emissor e os arquivos temporários.

```bash
docker stop circula-issuer
rm -- "$KEYCLOAK_LAB/localhost.crt" "$KEYCLOAK_LAB/localhost.key"
rmdir -- "$KEYCLOAK_LAB"
```

O capítulo 15 volta aos tokens de `dotnet user-jwts` em `Development` para testar a API e o banco de maneira independente do emissor. [Keycloak em container](https://www.keycloak.org/server/containers) · [TLS no Keycloak](https://www.keycloak.org/server/enabletls) · [Service accounts e mappers](https://www.keycloak.org/docs/latest/server_admin/)

[Validar JWT bearer no ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0) · [Tokens de desenvolvimento com dotnet user-jwts](https://learn.microsoft.com/aspnet/core/security/authentication/jwt-authn?view=aspnetcore-10.0) · [OpenAPI no ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/overview?view=aspnetcore-10.0)
