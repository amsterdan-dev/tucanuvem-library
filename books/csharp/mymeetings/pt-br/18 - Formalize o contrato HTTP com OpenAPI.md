# 18. Formalize o contrato HTTP com OpenAPI

Ao receber uma proposta, a API devolve o identificador do pedido. O código que liga a página à API precisa ler esse campo. Se ele mudar de nome, como descobrir a quebra antes de entregar o site?

## Mapa do capítulo

- Localizar no desenho do MyMeetings a fronteira entre o cliente web e a API.
- Dar nomes estáveis às operações e explicitar seus dados de entrada, respostas e códigos HTTP.
- Documentar sessão, antiforgery e autorização com o comportamento real dos controllers.
- Exportar e comparar o documento OpenAPI gerado em Release no Docker.
- Verificar o fluxo de cadastro, proposta e aprovação usando o contrato exportado.

## O que o cliente precisa saber sobre a API?

Até o [capítulo 17](17%20-%20Renove%20a%20assinatura%20e%20respeite%20o%20vencimento.md), os roteiros em Python já usavam as rotas do MyMeetings. Agora precisamos preparar um cliente TypeScript. Ele precisa saber, por exemplo, se o cadastro retorna um objeto ou só um status, se a aprovação recebe um corpo e em que operações deve enviar o token antiforgery. OpenAPI descreve essas decisões em um documento que a equipe pode ler, testar e entregar ao gerador de clientes.

![Diagrama C4 adaptado do capítulo 3. O cliente TanStack Start e SolidJS acessa a API .NET 10, que usa PostgreSQL e Mailpit no laboratório.](imagens/c4-containers-atual.png)

*Figura 1. Diagrama da stack desta edição, adaptado do C4 original de Kamil Grzybek.*

A fronteira que nos interessa é a chamada entre a aplicação web e a API. Os controllers continuam encaminhando o trabalho às fachadas. Quem consumir o contrato precisa conhecer a forma HTTP das operações. A organização interna do módulo, a tabela usada e o caminho da outbox são decisões da implementação. [Comunicação da API com os módulos no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#33-api-and-module-communication)

## 1. Dê nomes estáveis às operações

Um path como `/api/meetings/meetingGroupProposals` tem duas operações. `GET` lista as propostas da conta atual e `POST` envia uma nova proposta. Cada combinação de método e path recebe um `operationId`. A API usa o nome da rota do controller como fonte desse identificador. Assim, `createMeetingGroupProposal` pode continuar sendo a função pública do cliente quando a equipe reorganizar o código C#.

Antes desta etapa, a criação devolvia `new { id }`. A versão atual usa o record `MeetingGroupProposalCreated`, e o JSON continua sendo `{ "id": "…" }`. Dar um tipo à resposta permite que o gerador reconheça `id` como `uuid`. Fizemos o mesmo para o token antiforgery e para os dados da sessão. O corpo da proposta declara `name`, `city` e `countryCode` como obrigatórios e deixa `description` opcional. [Metadados OpenAPI nos controllers do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/include-metadata?view=aspnetcore-10.0)

```csharp
[HttpPost(Name = "createMeetingGroupProposal")]
[EndpointSummary("Envie uma proposta de grupo")]
[ProducesResponseType<MeetingGroupProposalCreated>(StatusCodes.Status200OK, "application/json")]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
public async Task<ActionResult<MeetingGroupProposalCreated>> Post(
    ProposeMeetingGroupRequest request, CancellationToken cancellationToken)
```

O atributo de resposta informa ao gerador o que o controller devolve. A criação da proposta já usava `200` no capítulo 6 e continua usando esse código. O cadastro retorna `202` com corpo vazio, porque a conta ainda precisa confirmar o e-mail. O login e a aprovação usam `204`, também sem corpo. Um cliente que chama `response.json()` em todo sucesso tentaria ler JSON em respostas vazias. O código HTTP faz parte do contrato tanto quanto os campos de um DTO.

| Operação gerada | Método e path | Sucesso esperado |
| --- | --- | --- |
| `getCsrfToken` | `GET /api/userAccess/csrf` | `200` com `token` e, quando necessário, o cookie antiforgery |
| `registerAccount` | `POST /api/registrations` | `202` sem corpo |
| `confirmRegistration` | `POST /api/registrations/confirm` | `204` sem corpo |
| `login` | `POST /api/userAccess/login` | `204` e o cookie de sessão |
| `getCurrentSession` | `GET /api/userAccess/me` | `200` com `id` e `canApprove` |
| `createMeetingGroupProposal` | `POST /api/meetings/meetingGroupProposals` | `200` com o ID da proposta |
| `approveMeetingGroupProposal` | `PATCH /api/administration/meetingGroupProposals/{proposalId}/accept` | `204` sem corpo |
| `listMeetingGroups` | `GET /api/meetings/meetingGroups` | `200` com uma lista de grupos |

O documento completo também cobre inscrições, agenda, cobranças e renovações. Em erros de validação, `application/problem+json` carrega os dados do problema e pode incluir os erros por campo. O cadastro ainda pode retornar `application/json` com os códigos de senha recusada do Identity. O roteiro verifica os dois formatos. A representação depende do caminho pelo qual a requisição foi recusada, e o cliente pode usar `Content-Type` antes de interpretar o corpo.

## 2. Documente a sessão e o token antiforgery

O módulo UserAccess define os nomes de cookies e do header. A configuração do Identity e o documento OpenAPI leem as mesmas constantes. Um transformer de operação usa os metadados `[Authorize]` e o método HTTP para acrescentar os requisitos. As leituras autenticadas precisam de `mymeetings.session`. As escritas enviam o cookie `mymeetings.csrf` e o token no header `X-CSRF-TOKEN`. Cadastro e login ocorrem antes da sessão de usuário, mas também passam pela validação antiforgery. [Proteção antiforgery no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0)

Uma escrita autenticada, como o envio da proposta, tem os três itens **no mesmo objeto** em `security`.

```json
{
  "security": [
    {
      "sessionCookie": [],
      "csrfCookie": [],
      "csrfHeader": []
    }
  ]
}
```

Em OpenAPI, os itens dentro desse objeto são requisitos simultâneos. Objetos diferentes no array representam alternativas. A categoria `apiKey` com localização `cookie` ou `header` indica o transporte desses valores. A criação da sessão continua no Identity do MyMeetings. [Security Requirement Object na especificação OpenAPI](https://spec.openapis.org/oas/v3.1#security-requirement-object)

Para enviar a proposta depois de entrar, o cliente conserva os cookies e busca um token antiforgery para a sessão atual. Em uma interface web de mesma origem, o navegador envia os cookies e o código usa o token do corpo da resposta para montar o header. O cookie de sessão é `HttpOnly`. Em uma chamada SSR, o servidor web precisa encaminhar os cookies na requisição e repassar `Set-Cookie` na resposta quando a API emitir ou apagar a sessão. O contrato descreve `Set-Cookie`. O transporte no cliente será implementado na sequência.

Quando não existe sessão, a rota autenticada devolve `401`. Uma conta comum autenticada recebe `403` na aprovação, pois a política exige permissão de moderação. Uma escrita que passa pela autenticação e falha na validação antiforgery recebe `400`. Separe os dois casos de `400` no exercício. O cadastro sem a proteção antiforgery é recusado antes do login. O envio de proposta sem cidade usa proteção válida e falha na validação dos dados. Para conferir o `400` de uma operação autenticada sem essa proteção, veja o `PATCH` da conta moderadora em `scripts/check-identity-release.py` no capítulo 10. O documento descreve as exigências. Os filtros e as políticas continuam aplicando as regras em execução.

## Duas diferenças no papel, uma quebra na tela

Escolha o retorno da criação da proposta. Chame o corpo da resposta de `resposta` e escreva a leitura do identificador, `resposta.id`. Faça a previsão agora. Para testar, espere até extrair o anexo no exercício 1 e concluir a comparação original. Numa cópia, altere só a descrição da operação. Recompile a API com a configuração de OpenAPI ativa e rode `./m lab scripts/export-openapi.py --check`. A comparação textual pode acusar diferença mesmo que aquela expressão ainda leia o mesmo número.

Volte à pasta original. Se usou o mesmo projeto Compose nas duas pastas, mantenha `COMPOSE_FILE=compose.yaml:compose.openapi.yaml` no terminal e recrie a API com `docker compose up -d --build api`. Confirme a igualdade com `./m lab scripts/export-openapi.py --check` antes de seguir. Desta vez imagine receber `{"proposalId":"…"}` no lugar de `{"id":"…"}`. Mantenha a expressão antiga. Onde ela encontraria `id`? Confira o nome no JSON real, depois no esquema da resposta. Complete a conferência no tipo gerado após o exercício 1 do capítulo 19. Se atualizar só a documentação, o tipo poderá prometer um campo que o servidor não envia.

A comparação com o arquivo guardado detecta uma mudança. Para saber quem ela afeta, precisamos da chamada que usa aquele campo. No capítulo 19, confira `response.data.id` em `submitProposal` no arquivo `apps/web/src/api/functions.ts`. Os cartões da página exibem o nome e a situação do pedido.

## 3. Gere o documento a partir da API que vai rodar

`Microsoft.AspNetCore.OpenApi` usa os metadados dos controllers para gerar OpenAPI 3.1. `WebContract` seleciona as ações MVC e acrescenta as informações de segurança. O servidor declarado no JSON tem URL `/`, então a porta descartável que o Docker escolhe não entra na versão do contrato. O arquivo `contracts/mymeetings.openapi.json` é a entrada para o cliente gerado. Um script exporta o documento com as chaves em ordem estável e, com `--check`, mostra qualquer diferença sem sobrescrever o arquivo. [Geração OpenAPI no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi?view=aspnetcore-10.0) · [Transformers de OpenAPI no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/customize-openapi?view=aspnetcore-10.0)

O Compose base mantém a rota do documento desativada. O arquivo `compose.openapi.yaml` habilita a exportação no laboratório, mesmo com a API publicada em Release. Isso permite comparar o contrato e testar a configuração de produção da aplicação na mesma etapa. As rotas da aplicação mantêm as próprias exigências de autenticação com ou sem o documento habilitado.

## Exercício 1 · Aplique o contrato ao ambiente do capítulo 17

Continue na pasta `mymeetings-livro` com os arquivos do capítulo 17. Use Bash, Docker com Compose. Todos os blocos usam o mesmo terminal e um projeto Compose descartável. Suba primeiro com a configuração base e capture o histórico de migrations, que esta etapa vai preservar.

```bash
COMPOSE_PROJECT_NAME="mymeetings-cap18-ensaio-$(./m hex 5)" || exit 1
export COMPOSE_PROJECT_NAME
export COMPOSE_FILE=compose.yaml
export MYMEETINGS_HTTP_PORT=0
export MYMEETINGS_MAIL_PORT=0
export MYMEETINGS_WORKER_MODE=all
export MYMEETINGS_SUBSCRIPTION_WORKER_MODE=all

docker compose up -d --build
BASE_URL="http://$(docker compose port api 8080)"
./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 --max-time 6 "$BASE_URL/health/ready"
printf '\n'

query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -At -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

BANCO="$(docker compose ps -q postgres)"
HISTORICO="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco, o histórico e o contrato HTTP." >&2' ERR
  test -n "$BANCO"
  test "$(printf '%s\n' "$HISTORICO" | wc -l | tr -d '[:space:]')" = 11
)
```

Baixe o [anexo incremental do capítulo 18](arquivos/mymeetings-capitulo-18-contrato-openapi.tar.gz) ao lado de `MyMeetings.slnx`. Ele contém os metadados, o Compose de exportação, o JSON versionado e os scripts de verificação. Aplique os arquivos e compare o documento gerado pela API com a cópia do anexo.

```bash
./m tar -tzf mymeetings-capitulo-18-contrato-openapi.tar.gz
./m tar -xzf mymeetings-capitulo-18-contrato-openapi.tar.gz

export COMPOSE_FILE=compose.yaml:compose.openapi.yaml
docker compose up -d --build
(
  set -e
  trap 'echo "Confira o banco, o histórico e o contrato HTTP." >&2' ERR
  test "$(docker compose ps -q postgres)" = "$BANCO"
  test "$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')" = "$HISTORICO"
  ./m lab scripts/export-openapi.py --check
)
```

Depois de uma alteração intencional na API, `./m lab scripts/export-openapi.py` atualiza o JSON do contrato. Leia o diff e rode `--check` de novo. Nesta etapa o arquivo já vem no anexo para você comparar a saída do seu build.

## Exercício 2 · Compare o contrato ao fluxo real

O roteiro confere as 24 operações, os parâmetros de rota, as referências para schemas e os requisitos de segurança. Depois usa a API em vez de consultar só o arquivo. O Mailpit entrega o código de confirmação, a conta entra com cookie, a proposta chega à moderação e só a conta com a permissão consegue aprová-la. O grupo aparece no catálogo.

```bash
./m lab scripts/check-openapi-flow.py

docker compose up -d --no-deps --force-recreate api
./m lab scripts/export-openapi.py --check

export COMPOSE_FILE=compose.yaml
docker compose up -d --no-deps --force-recreate api
BASE_URL="http://$(docker compose port api 8080)"
./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 --max-time 6 "$BASE_URL/health/ready"
printf '\n'
(
  set -e
  trap 'echo "Confira o banco, o histórico e o contrato HTTP." >&2' ERR
  test "$(./m curl -sS -o /dev/null -w '%{http_code}' "$BASE_URL/openapi/v1.json")" = 404
  test "$(./m curl -sS -o /dev/null -w '%{http_code}' "$BASE_URL/api/meetings/meetingGroups")" = 401
)
```

A primeira recriação muda o processo e pode mudar a porta. O JSON continua equivalente. A segunda volta ao Compose base. O documento deixa de ser servido, e o catálogo ainda exige sessão.

## Exercício 3 · Rode as suítes em Release

O SDK do Docker executa as suítes de domínio e infraestrutura preservadas. O exercício anterior cobre os resultados HTTP reais.

```bash
docker run --rm \
  --mount "type=bind,source=$PWD,target=/referencia,readonly" \
  mcr.microsoft.com/dotnet/sdk:10.0.405 sh -ec '
    mkdir /tmp/mymeetings
    cp -R /referencia/global.json /referencia/src /referencia/tests /tmp/mymeetings/
    cd /tmp/mymeetings
    dotnet test tests/MyMeetings.Payments.Domain.Tests \
      --configuration Release -p:NuGetAuditMode=all
    dotnet test tests/MyMeetings.Meetings.Domain.Tests \
      --configuration Release -p:NuGetAuditMode=all
    dotnet test tests/MyMeetings.Meetings.Infrastructure.Tests \
      --configuration Release -p:NuGetAuditMode=all
  '
docker compose down
```

Espere 49 testes nas três suítes. No [próximo capítulo](19%20-%20Gere%20o%20cliente%20TypeScript%20e%20renderize%20a%20primeira%20interface.md), vamos gerar o cliente TypeScript com Orval e usá-lo a partir do TanStack Start com SolidJS, encaminhando cookies e token antiforgery no fluxo SSR.
