# 10. Cadastre, confirme e autentique uma conta

Rui cadastrou o endereço de e-mail de Lia por engano. Ela recebeu uma mensagem. Isso significa que Rui pode entrar como Lia? E que Lia pode moderar um grupo?

## Mapa do capítulo

- Atribuir ao cadastro, à confirmação e à sessão suas responsabilidades.
- Guardar contas e permissões no PostgreSQL com ASP.NET Core Identity e EF Core.
- Confirmar uma conta por e-mail no Mailpit e proteger operações HTTP com antiforgery.
- Vincular a proposta e a decisão ao ID da sessão e verificar autorização em Release no Docker.

## Lia agora precisa da própria conta

No [capítulo 9](09%20-%20Autorize%20e%20aplique%20a%20aprova%C3%A7%C3%A3o.md), a pauta e a aprovação já passavam por uma política de autorização. O exercício usava chaves descartáveis para montar identidades de teste, e Meetings ainda atribuía um ID fixo a todas as propostas. Agora Lia pode se cadastrar, confirmar que recebe e-mails naquele endereço e entrar. A proposta passa a carregar o ID da conta autenticada.

![Quadro original do cadastro. Um pedido de inscrição inicia a verificação por e-mail. Depois da confirmação, o fluxo cria a identidade que poderá atuar no sistema.](imagens/cadastro.jpg)

*Figura 1. Quadro de Event Storming do cadastro. Kamil Grzybek, licença MIT.*

Leia o quadro procurando dois fatos. O primeiro é **cadastro solicitado**. O segundo é **e-mail confirmado**. Entre eles a conta existe e a sessão ainda não pode começar. O projeto original representa o fluxo em Registrations e liga a confirmação à criação da conta em UserAccess. Neste laboratório mantemos as entradas com responsabilidades próprias. O controller de Registrations cuida da inscrição, do e-mail e da confirmação. UserAccess usa o store do Identity para persistir a conta e o estado de confirmação. A conta começa com `EmailConfirmed = false`, o que permite explorar o fluxo antes de acrescentar mensagens de integração ao cadastro. [Cadastro no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#23-event-storming) · [ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0)

## 1. Aplique a etapa ao banco do capítulo 9

Continue na pasta `mymeetings-livro`. Use Bash, Docker com Compose. Os comandos criam um projeto Compose próprio para os exercícios e deixam o Docker escolher as portas locais. Na versão do capítulo 9, faça uma proposta de referência usando o comportamento que já existia.

```bash
COMPOSE_PROJECT_NAME="mymeetings-cap10-ensaio-$(./m hex 5)" || exit 1
export COMPOSE_PROJECT_NAME
export COMPOSE_FILE=compose.yaml
export MYMEETINGS_HTTP_PORT=0
export MYMEETINGS_MAIL_PORT=0

docker compose up -d --build
BASE_URL="http://$(docker compose port api 8080)"
./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 --max-time 5 \
  "$BASE_URL/health/ready"
printf '\n'

ANTIGA="$(./m curl -fsS -H 'Content-Type: application/json' \
  --data '{"name":"Proposta do capítulo 9","city":"Recife","countryCode":"BR"}' \
  "$BASE_URL/api/meetings/meetingGroupProposals" |
  docker run --rm -i --network none python:3.13-slim python -c 'import json, sys; from uuid import UUID; print(UUID(json.load(sys.stdin)["id"]))')"

query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -At -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

ANTES="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
BANCO="$(docker compose ps -q postgres)"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test -n "$BANCO"
  printf '%s\n' "$ANTIGA"
)
```

Baixe o [anexo incremental do capítulo 10](arquivos/mymeetings-capitulo-10-identidade.tar.gz), salve-o ao lado de `MyMeetings.slnx` e aplique os arquivos.

```bash
./m tar -tzf mymeetings-capitulo-10-identidade.tar.gz
./m tar -xzf mymeetings-capitulo-10-identidade.tar.gz

docker compose up -d --build
DEPOIS="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(docker compose ps -q postgres)" = "$BANCO"
  test "$(printf '%s\n' "$DEPOIS" | head -n 3)" = "$ANTES"
  test "$(printf '%s\n' "$DEPOIS" | wc -l | tr -d '[:space:]')" = 4
  test "$(query_db -c "SELECT count(*) FROM meetings.meetinggroupproposals WHERE id = '$ANTIGA'::uuid;")" = 1
  printf '%s\n' "$DEPOIS"
)
```

A migration `004_create_users_identity.sql` cria o schema `users` e as tabelas do Identity. Ela preserva a proposta de demonstração e as três linhas do histórico anterior. O autor dessa proposta continua sendo o membro fixo da etapa anterior. A lista de uma conta criada agora só mostra propostas com o ID dela.

O anexo também contém o `AccountsDbContext` e a factory que o EF CLI usa para gerar o SQL. O SQL foi gerado com `dotnet ef dbcontext script` para representar o modelo inicial do Identity. A primeira declaração foi ajustada para `CREATE SCHEMA IF NOT EXISTS users`, uma instrução direta do PostgreSQL. O **DbUp** aplica o arquivo versionado e guarda o histórico. O **EF Core** executa as operações do store durante o uso da aplicação. É o mesmo PostgreSQL, com responsabilidades separadas. [dotnet ef dbcontext script](https://learn.microsoft.com/ef/core/cli/dotnet#dotnet-ef-dbcontext-script) · [Npgsql para EF Core](https://www.npgsql.org/efcore/)

## 2. Confirme a conta antes de emitir a sessão

No projeto `MyMeetings.UserAccess.Infrastructure`, `MeetingIdentity.cs` liga o store EF Core ao ASP.NET Core Identity. A chave `Guid` identifica a conta e cabe no tipo de ID que Meetings já usa. O e-mail serve como nome de usuário para login. Quando Lia se cadastra, `UserManager.CreateAsync` valida os dados e armazena um hash da senha. O login compara a senha enviada com esse hash. Depois de confirmar a conta, cinco tentativas inválidas acionam um bloqueio de cinco minutos nesta configuração. [Opções do Identity](https://learn.microsoft.com/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-10.0)

No controller de Registrations, o Identity gera um código de confirmação com prazo de duas horas. O `RegistrationMail` entrega o ID da conta e o código por SMTP ao Mailpit. Em uma aplicação com frontend, a tela pode guiar a pessoa até a etapa de confirmação. Neste laboratório a confirmação é um POST com esses dados no corpo. Abrir a caixa de e-mail apenas permite consultar a mensagem. O estado muda quando o Identity valida o código da conta.

| Requisição | Efeito |
| --- | --- |
| `GET /api/userAccess/csrf` | Prepara o cookie antiforgery e devolve o token que será enviado no header. |
| `POST /api/registrations` | Cria a conta pendente e envia o código. |
| `POST /api/registrations/resend` | Reenvia um código quando a conta ainda aguarda confirmação. |
| `POST /api/registrations/confirm` | Confere o código e confirma a conta. |
| `POST /api/userAccess/login` | Valida a senha e, se a conta puder entrar, emite a sessão. |
| `GET /api/userAccess/me` | Mostra o ID da sessão e se ela pode aprovar propostas. |
| `POST /api/userAccess/logout` | Encerra a sessão no cliente. |

O envio por SMTP ocorre depois da criação da conta. Se a entrega falhar, o estado pendente continua no banco e o reenvio pode ser solicitado. O Mailpit é uma caixa de teste na rede do Compose. O roteiro consulta sua API para verificar a mensagem sem enviar e-mails a pessoas reais. [Confirmação de conta no ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/accconfirm?view=aspnetcore-10.0) · [API do Mailpit](https://mailpit.axllent.org/docs/api-v1/)

## Quatro recusas que pedem ações diferentes

Separe quatro tentativas. Mude uma condição por vez e guarde apenas a operação e o código de resposta. Nunca copie uma senha, um cookie ou o link de confirmação para a ficha.

| Tentativa | O que conferir | Próxima ação |
| --- | --- | --- |
| Entrar antes de confirmar o endereço | `401` no login | Concluir a confirmação no e-mail do laboratório |
| Abrir a pauta sem uma sessão | `401` na rota protegida | Entrar com a conta confirmada |
| Aprovar com sessão válida de membro | `403` | Conferir o papel exigido para a decisão |
| Aprovar como administradora sem a prova da escrita | `400` | Obter o token antifalsificação para aquela sessão |

As duas primeiras linhas devolvem o mesmo número, mas falharam em operações diferentes. Uma página que trate todo `401` como “senha errada” manda a pessoa repetir algo que pode estar correto. Use a operação e as condições conhecidas do ensaio para diagnosticar o caso.

## 3. Entenda a sessão e o token antiforgery

Abra `SessionsController.cs`. O login pede ao `SignInManager` que valide a senha levando em conta o estado da conta e o lockout. Se for permitido, o Identity envia um cookie de sessão na resposta.

```csharp
var result = await sessions.PasswordSignInAsync(
    request.Email.Trim(), request.Password, isPersistent: false, lockoutOnFailure: true);

return result.Succeeded ? NoContent() : Unauthorized();
```

O cookie `mymeetings.session` tem `HttpOnly` e o ticket da sessão vale por 30 minutos. Data Protection protege o ticket e usa chaves no volume `identity-keys`. Ao recriar a API, o novo processo pode abrir um ticket ainda válido. O código usa cookies `Secure` por padrão. O Compose de desenvolvimento desta etapa permite HTTP no endereço local. [Configuração de Data Protection](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0)

O navegador envia o cookie automaticamente. Nas escritas, o filtro antiforgery também exige um token no header `X-CSRF-TOKEN`. O cliente obtém esse token por `GET /api/userAccess/csrf` e preserva o cookie antiforgery. Depois do login, ele solicita um token de requisição novo, associado à identidade que acabou de entrar. O script comprova a diferença tentando enviar uma proposta com o token obtido antes do login. [Antiforgery no ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0)

## 4. Use a identidade na proposta e na decisão

Em Meetings, tanto o comando de criação quanto a consulta recebem o ID da sessão. Outra pessoa autenticada tem outro ID e vê a sua própria lista. Em Administration, a política do capítulo 9 ainda exige `meetings.proposals.approve`. Agora essa permissão vem do papel `Administrator` guardado no Identity. A decisão continua sendo auditada com o ID da pessoa que a tomou.

O cadastro público cria contas de membro. Para o laboratório, um operador cria uma conta administrativa separada pelo comando `provision-admin` dentro do container. Ele recebe a senha pela entrada padrão e grava o papel, a permissão e a associação da conta em uma transação. A operação de preparação confirma o e-mail da conta administrativa local. O roteiro usa uma senha descartável, armazenada pelo Identity como hash.

## Exercícios

### Exercício 1 · Passe do e-mail à aprovação autenticada

No mesmo terminal do ensaio, execute o roteiro. Se quiser observar a mensagem visualmente, o segundo comando indica a porta local da caixa do Mailpit.

```bash
./m lab scripts/check-identity-release.py
docker compose port mail 8025
```

| Tentativa | O que verificar |
| --- | --- |
| Cadastro com token antiforgery | O Mailpit recebe a mensagem e o login ainda retorna `401` antes da confirmação. |
| Reenvio e confirmação | Um e-mail novo chega para a mesma conta, um código inválido recebe `400` e o válido confirma. |
| Login válido e envio da proposta | O cookie é `HttpOnly`, e a proposta guarda o ID do membro. Uma segunda conta tem lista própria. |
| Bloqueio | Depois de cinco senhas inválidas, até a senha correta recebe `401` enquanto o bloqueio estiver ativo. |
| Aprovação | Sem sessão retorna `401`, membro recebe `403`, e admin sem o token antiforgery recebe `400`. Com sessão, permissão e token válidos, o admin recebe `204`. |
| Retomada e saída | Meetings mostra `Accepted`, o logout encerra a sessão do admin e outra sessão válida continua após recriar a API. |

Nos logs, procure o ambiente `Production` e os eventos de confirmação dos comandos de proposta. O roteiro confere a ausência das credenciais de teste nos logs da API. O próprio arquivo de teste gera os dados de exemplo a cada execução. A API e o migrador usam os estágios publicados em **Release**.

### Exercício 2 · Confira o schema e repita as verificações anteriores

```bash
query_db -c "SELECT table_name FROM information_schema.tables WHERE table_schema = 'users' ORDER BY table_name;"
docker compose run --rm --no-deps migrator
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')" = "$DEPOIS"
)

docker run --rm \
  --mount "type=bind,source=$PWD,target=/referencia,readonly" \
  mcr.microsoft.com/dotnet/sdk:10.0.405 sh -ec '
    mkdir /tmp/mymeetings
    cp -R /referencia/global.json /referencia/src /referencia/tests /tmp/mymeetings/
    cd /tmp/mymeetings
    dotnet test tests/MyMeetings.Meetings.Domain.Tests \
      --configuration Release -p:NuGetAuditMode=all
    dotnet test tests/MyMeetings.Meetings.Infrastructure.Tests \
      --configuration Release -p:NuGetAuditMode=all
  '
```

Entre as tabelas devem aparecer `AspNetUsers`, `AspNetRoles` e `AspNetRoleClaims`. Compare o papel com a permissão que a política exige. O papel agrupa as permissões, e a política verifica a ação específica. O histórico continua com quatro scripts e os 13 testes anteriores devem passar.

Ao terminar, use `docker compose down` no terminal do ensaio. A proposta já chega a `Accepted` com o autor e a decisão vinculados a contas reais. No [próximo capítulo](11%20-%20Publique%20o%20grupo%20no%20cat%C3%A1logo.md) vamos criar o grupo a partir dessa proposta e torná-lo visível no catálogo.
