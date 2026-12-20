# 14. Autenticação, autorização e OpenAPI

A leitora pode consultar um exemplar, mas só a equipe do balcão registra a saída. Ao receber uma tentativa de retirada, a biblioteca precisa primeiro reconhecer quem está pedindo. Só então pode conferir o que essa pessoa tem permissão para fazer. Vamos testar as duas decisões separadamente.

## Mapa do capítulo

- Fazer o host validar JWT e exigir permissões nas operações de escrita.
- Usar o SDK para emitir tokens apenas no laboratório.
- Entender o papel de um emissor de identidade e documentar a API com OpenAPI.

## Quem é o cliente e o que ele pode fazer?

A API deve saber se a credencial é válida e depois se autoriza a operação. **Autenticação** cria uma identidade a partir de credenciais validadas. **Autorização** usa essa identidade para decidir acesso. Um leitor autenticado pode consultar o catálogo e recibos no ambiente desta biblioteca. A função `librarian` permite cadastrar exemplares, emprestar e devolver. O código de membro no pedido identifica quem retirou a cópia. Ele não é a identidade do operador que está fazendo a chamada.

A partir daqui, confira `app.MapCatalog(secure: true)`. No capítulo 9B exigimos uma escolha explícita nesse ponto. Omitir o argumento impede a compilação. Passar `false` deixa o catálogo aberto mesmo que o middleware esteja registrado. A primeira chamada sem token é o teste para esse erro.

No laboratório, `dotnet user-jwts` emite tokens assinados com uma chave local e configura emissor e audiência de desenvolvimento para o projeto. Em produção, receberemos tokens de um emissor autorizado via OIDC e validaremos assinatura, emissor, audiência e validade no middleware. A aplicação não publica um endpoint que assina tokens. Use HTTPS para proteger o token em trânsito e trate o header `Authorization` como credencial. A role aceita depende do contrato com o emissor. Aqui produção espera a claim individual ou em array configurada em `Auth:RoleClaim`, com valor padrão `role`.

O pacote JWT traz dependências transitivas. Fixamos `Microsoft.Bcl.Cryptography` em `10.0.16` para garantir que o restore selecione um patch com a correção publicada em dezembro de 2026. Use `dotnet list package --vulnerable --include-transitive` para verificar o grafo restaurado depois de futuras atualizações. [Aviso oficial de segurança](https://github.com/advisories/GHSA-jhxf-6qff-p2jg)

```bash
# dev A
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
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.AllowDuplicateProperties = false);
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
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

### Dois leitores no mesmo pedido

Imagine que o balcão envie `{"memberCode":"LEITOR-42","memberCode":"LEITOR-87"}`. Os dois códigos passam pela regra de formato. Qual dos dois você escreveria no empréstimo? O risco aparece antes de `Borrow`. Se uma ferramenta de conferência guardar o primeiro valor e a API escolher o último, as duas vão divergir sobre o responsável pelo livro.

A [seção 4 da RFC 8259](https://www.rfc-editor.org/rfc/rfc8259#section-4) recomenda nomes únicos e explica por que programas podem discordar diante de repetições. O [System.Text.Json do .NET 10](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0) aceita nomes repetidos por padrão. Escolhemos recusar esse corpo em todas as rotas da API. Com `AllowDuplicateProperties = false`, a leitura do objeto lança `JsonException`. A [conversão do corpo em parâmetros da Minimal API](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/parameter-binding?view=aspnetcore-10.0) falha com `400` antes da chamada ao caso de uso. A regra de formato continua necessária para quem envia um único código inválido.

Essa escolha pode quebrar um cliente antigo que repetia o campo até quando os valores coincidiam. Antes de aplicá-la a uma API em uso, teste amostras sintéticas dos formatos aceitos com os clientes. Reenviar a requisição inteira é outro problema. Cada corpo pode estar bem formado e ainda assim disputar o mesmo exemplar.

## Siga uma chamada protegida

1. O cliente solicita um *access token* ao emissor. Um cliente de usuário pode levar a pessoa à tela de login do provedor. Para comunicação entre aplicações, o cliente usa sua própria identidade. O Circula só participa quando chega um pedido ao seu endpoint.
2. O cliente envia `Authorization: Bearer <token>`. O middleware consulta a configuração pública do emissor e as chaves públicas anunciadas por ele para validar a assinatura.
3. O middleware valida a credencial e constrói a identidade. Entre os dados avaliados estão emissor, audiência e validade. A audiência identifica a API destinatária.
4. A policy usa essa identidade. Leituras pedem uma identidade válida. Escritas também exigem a role `librarian`. Com a permissão aprovada, a requisição chega ao caso de uso e ainda pode encontrar o exemplar ocupado.

OIDC descreve a autenticação do usuário e a descoberta do provedor. OAuth define como o cliente obtém um *access token* para chamar a API. Um *ID token* é destinado ao cliente que fez o login e responde sobre a identidade autenticada. Para chamar o Circula, envie um *access token* destinado à API. [Autenticação JWT no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0)

## Gere credenciais locais e confira

Pare a API antiga. No **terminal B**, na raiz da solução, gere as duas credenciais antes de iniciar o servidor. Mantenha esse terminal aberto. Quem vai enviar o token é o cliente `curl`. O processo da API precisa da configuração de validação gravada pela ferramenta, não das variáveis com os tokens.

`dotnet user-jwts` pode alterar o `.csproj` e `appsettings.Development.json` na pasta montada. O SDK guarda as chaves no volume do usuário do container. Se você trocar de projeto Compose ou perder esse volume, gere os tokens de novo e reinicie o servidor. Faça o exercício em uma cópia de trabalho. Evite imprimir tokens, anexar cabeçalhos a relatórios ou usar `curl -v` nas chamadas autenticadas.

```bash
# dev B
READ_TOKEN="$(dotnet user-jwts create --project src/Circula.Api --name reader --audience circula-local --output token)"
WRITE_TOKEN="$(dotnet user-jwts create --project src/Circula.Api --name librarian --role librarian --audience circula-local --output token)"
export READ_TOKEN WRITE_TOKEN
```

Em **dev A**, o Compose já configurou `Development` e a conexão. O comando explicita o ambiente para mostrar o que mudará ao trocar de emissor. Use `--no-launch-profile` para manter a configuração do laboratório.

```bash
# dev A
export ASPNETCORE_ENVIRONMENT=Development
dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://0.0.0.0:5086
```

No terminal onde os tokens estão presentes, rode as chamadas abaixo. A primeira deve retornar `401`, a segunda `403`, a terceira `201` e a última deve imprimir `true`, confirmando o esquema, as respostas de autorização e o acesso anônimo à verificação de saúde.

```bash
# dev B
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

Se alguém remover a exigência de uma permissão no código, o que um documento OpenAPI salvo ontem consegue impedir? O JSON sozinho não barra requisições. Por isso você verificou tanto o contrato quanto os códigos HTTP. Na primeira resposta, procure `WWW-Authenticate: Bearer`. Na segunda, a credencial já foi aceita, mas a pessoa não tem permissão para a operação.

OpenAPI descreve métodos, caminhos e representações em um documento que outras ferramentas conseguem ler. O JSON está disponível apenas no ambiente `Development` para este projeto. A documentação produzida pelo framework parte dos metadados dos handlers e deve ser conferida ao mudar o contrato. As verificações HTTP ainda definem se o servidor cumpre o que descreve.

Os transformers publicam o esquema Bearer e descrevem `401` e `403`. Eles leem os metadados dos endpoints para deixar a verificação de saúde anônima no contrato. As policies aplicam as permissões em runtime. [Personalizar OpenAPI](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/customize-openapi?view=aspnetcore-10.0)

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

## Isole o emissor na rede do laboratório

Pare a API em A. O projeto ganha um arquivo Compose complementar. O serviço `certificado` cria uma chave e um certificado de dois dias para o nome `issuer`. Só esse serviço curto prepara o volume como administrador. A chave fica com o usuário do Keycloak, que recebe o volume em modo de leitura. O arquivo que volta para o projeto é o certificado público.

**Arquivo `compose.oidc.yaml`**

```yaml
services:
  certificado:
    build: ./dev
    user: "0:0"
    volumes:
      - tls:/tls
    command:
      - bash
      - -ec
      - |
        umask 077
        openssl req -x509 -nodes -newkey rsa:3072 -sha256 -days 2 \
          -subj '/CN=issuer' -addext 'subjectAltName=DNS:issuer' \
          -keyout /tls/issuer.key -out /tls/issuer.crt
        chown 1000:0 /tls/issuer.key /tls/issuer.crt
        cat /tls/issuer.crt

  issuer:
    image: quay.io/keycloak/keycloak:26.8.3
    volumes:
      - tls:/tls:ro
      - ./laboratorio/keycloak/circula-realm.json:/opt/keycloak/data/import/circula-realm.json:ro
    command:
      - start-dev
      - --import-realm
      - --hostname=https://issuer:8443
      - --https-certificate-file=/tls/issuer.crt
      - --https-certificate-key-file=/tls/issuer.key

volumes:
  tls:
```

Na máquina, mantenha `dev` e `postgres` rodando e acrescente o emissor. O primeiro `-f` informa a base. O segundo inclui os dois serviços deste laboratório. A imagem do gerador usa o mesmo Dockerfile da bancada.

```bash
# Máquina
docker compose -f compose.yaml -f compose.oidc.yaml build certificado
docker compose -f compose.yaml -f compose.oidc.yaml run --rm -T certificado > laboratorio/keycloak/issuer.crt
docker compose -f compose.yaml -f compose.oidc.yaml up -d issuer
docker compose -f compose.yaml -f compose.oidc.yaml logs --follow issuer
```

Quando `up -d` devolve o terminal, o processo pode ainda estar importando o realm. Aguarde a mensagem `Listening on` com `https://0.0.0.0:8443` nos logs antes de consultar o emissor. Ctrl+C encerra o acompanhamento dos logs. O emissor continua em segundo plano. Se o certificado expirar, remova o serviço `issuer` como no fim da seção e repita o bloco.

Em B, confira se o emissor anunciado é exatamente o que a API vai validar. O endereço só é resolvido de dentro da rede do Compose. `--cacert` indica qual certificado aceitar para esta chamada.

```bash
# dev B
ISSUER=https://issuer:8443/realms/circula
CA=/work/laboratorio/keycloak/issuer.crt
openssl x509 -in "$CA" -noout -subject
curl -fsS --cacert "$CA" \
  "$ISSUER/.well-known/openid-configuration" | jq -e --arg issuer "$ISSUER" '.issuer == $issuer'
```

Procure `CN = issuer` e `true`. Se o DNS funcionar mas a conexão for recusada, confira a inicialização do Keycloak. Se houver erro de certificado, confira o nome e o prazo antes de tentar de novo.

Em seguida, obtenha os dois tokens no mesmo terminal. Os nomes em minúsculas separam as credenciais do Keycloak das que o SDK criou. Se os tokens expirarem durante a experiência, repita este bloco.

```bash
# dev B
read_token=$(curl -fsS --cacert "$CA" \
  --user circula-reader:circula-reader-lab -d grant_type=client_credentials \
  "$ISSUER/protocol/openid-connect/token" | jq -er '.access_token')
write_token=$(curl -fsS --cacert "$CA" \
  --user circula-writer:circula-writer-lab -d grant_type=client_credentials \
  "$ISSUER/protocol/openid-connect/token" | jq -er '.access_token')
```

Em **dev A**, execute o mesmo código com a configuração `Production`. As variáveis abaixo só valem para este processo. O caminho absoluto resolve o certificado mesmo quando o diretório da API é diferente do terminal. O emissor usa HTTPS. A porta HTTP da API está publicada só no loopback da máquina para o exercício. Um serviço real precisa de HTTPS também na entrada da API.

```bash
# dev A
ASPNETCORE_ENVIRONMENT=Production \
Auth__Authority=https://issuer:8443/realms/circula \
Auth__Audience=circula \
SSL_CERT_FILE=/work/laboratorio/keycloak/issuer.crt \
dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://0.0.0.0:5086
```

No terminal dos tokens, confronte as permissões.

```bash
# dev B
curl -i -H "Authorization: Bearer $read_token" http://127.0.0.1:5086/books
curl -i -H "Authorization: Bearer $read_token" -H 'Content-Type: application/json' \
  -d '{"title":"Catálogo do laboratório"}' http://127.0.0.1:5086/books
curl -i -H "Authorization: Bearer $write_token" -H 'Content-Type: application/json' \
  -d '{"title":"Catálogo do laboratório"}' http://127.0.0.1:5086/books
```

Espere `200`, `403` e `201`. Para observar a validação de audiência, reinicie a API com `Auth__Audience=outra-api`. A leitura com o mesmo token deve receber `401` antes da avaliação da role. Encerre a API e limpe o emissor e os arquivos temporários.

Em B, remova os tokens da sessão e o certificado público da pasta de trabalho.

```bash
# dev B
unset read_token write_token READ_TOKEN WRITE_TOKEN
rm -- "$CA"
```

Na máquina, pare e remova apenas o serviço do emissor. O próximo ensaio gera outro par de chaves no volume `tls`.

```bash
# Máquina
docker compose -f compose.yaml -f compose.oidc.yaml rm -fs issuer
```

### Reutilize a combinação de arquivos

Cada comando do laboratório escolheu a configuração base e a do emissor, nessa ordem. Se omitir o segundo arquivo, o Compose desconhece `issuer`. Antes de outra rodada, verifique quais serviços a combinação define. A opção `--services` lista só os nomes.

```bash
# Máquina
docker compose -f compose.yaml -f compose.oidc.yaml config --services
```

**Acrescente em `m`**

```sh
    oidc)   docker compose -f compose.yaml -f compose.oidc.yaml "$@" ;;
```

**Ajuda de `m`**

```text
  oidc [argumentos]       Usar o Compose com o emissor local
```

Compare com `./m oidc config --services`. Quando repetir o laboratório, `./m oidc build certificado`, `./m oidc run --rm -T certificado > laboratorio/keycloak/issuer.crt`, `./m oidc up -d issuer` e `./m oidc logs --follow issuer` mantêm a sequência original. O redirecionamento continua na máquina. Ele grava o certificado público no arquivo que o cliente usa. Encerre com `./m oidc rm -fs issuer`.

No capítulo 15, o container de testes gera seus próprios tokens com `dotnet user-jwts` em `Development`. Ele funciona mesmo depois de encerrar o emissor. [Keycloak em container](https://www.keycloak.org/server/containers) · [TLS no Keycloak](https://www.keycloak.org/server/enabletls) · [Service accounts e mappers](https://www.keycloak.org/docs/latest/server_admin/)

[Validar JWT bearer no ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0) · [Tokens de desenvolvimento com dotnet user-jwts](https://learn.microsoft.com/aspnet/core/security/authentication/jwt-authn?view=aspnetcore-10.0) · [OpenAPI no ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/overview?view=aspnetcore-10.0)
