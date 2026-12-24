# 20. Cadastre, confirme e aprove pelo navegador

Bia acabou de aprovar o grupo em uma aba. A página de Lia, aberta há alguns minutos, ainda diz “Em avaliação”. Bia precisa aprovar outra vez?

## Mapa do capítulo

- Usar os formulários de cadastro e confirmação com o cliente gerado pelo Orval.
- Acompanhar a passagem da conta pendente para uma sessão autenticada.
- Moderar uma proposta em outra sessão e distinguir a decisão administrativa da publicação em Meetings.
- Testar no Chromium o fluxo de ponta a ponta com contas separadas e Mailpit no Docker.

## Lia ainda precisa de uma conta

No [capítulo 19](19%20-%20Gere%20o%20cliente%20TypeScript%20e%20renderize%20a%20primeira%20interface.md), começamos o ensaio com uma conta preparada pelo teste. Agora Lia cria a própria conta pela interface. Ela solicita o cadastro, confirma o e-mail, entra e propõe um grupo. Outra pessoa entra com a permissão de moderação e aprova. Lia volta ao catálogo para ver o resultado.

![Quadro original de Event Storming do cadastro. Uma solicitação inicia a verificação por e-mail, e a confirmação permite que a identidade atue no sistema.](imagens/cadastro.jpg)

*Figura 1. Quadro de Event Storming do cadastro. Kamil Grzybek, licença MIT.*

A figura ajuda a acompanhar os dois fatos que já estudamos no capítulo 10. Solicitar cadastro inicia o fluxo de verificação. Confirmar o e-mail libera o login. A interface dá a Lia um lugar para executar cada passo e observar o que o sistema aceitou. [Event Storming do cadastro no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#23-event-storming)

## 1. Diferencie a solicitação, a confirmação e a sessão

O formulário em `cadastro.tsx` envia e-mail e senha à função de servidor `requestRegistration`. Ela usa `writeWithCsrf` e a função `registerAccount` do Orval. O `202 Accepted` vem com corpo vazio. A tela mostra “Solicitação recebida” e leva à confirmação. O texto é genérico porque o backend também responde com `202` quando já existe uma conta com aquele e-mail. O frontend pode informar a próxima ação sem revelar a existência de uma conta. [Confirmação de conta no ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/accconfirm?view=aspnetcore-10.0)

O cadastro e o reenvio expõem um caso que o transporte do capítulo 19 ainda precisava cobrir. Além de `204`, uma operação com `202` pode devolver zero bytes. Se o mutator chamasse `response.json()` nesse caso, o pedido já aceito pela API apareceria como falha na tela. Agora o mutator lê o corpo e só interpreta JSON quando ele veio preenchido. O código continua preservando os headers para encaminhar cookies.

```ts
if (!response.ok) throw new ApiError(response.status)
const content = await response.text()
const data: unknown = content ? JSON.parse(content) : undefined
return { status: response.status, data, headers: response.headers } as T
```

| Ação no navegador | Operação OpenAPI | O que significa a resposta de sucesso |
| --- | --- | --- |
| Solicitar cadastro | `registerAccount` | `202` indica que a API aceitou a solicitação. A conta ainda precisa confirmar o e-mail. |
| Pedir outro código | `resendRegistrationConfirmation` | `202` confirma a solicitação de reenvio. O envio depende de existir uma conta pendente. |
| Informar o identificador e o código | `confirmRegistration` | `204` confirma o e-mail. O formulário oferece o caminho para entrar. |
| Entrar | `login` | `204` com `Set-Cookie` inicia a sessão quando o Identity aceita os dados. |

No laboratório, o Mailpit recebe o e-mail dentro do Docker. Ele mostra o identificador da conta e o código que o formulário espera. O código vai no corpo da requisição, e a sessão só aparece depois de entrar. O formulário de reenvio tem um estado separado, então sua mensagem de sucesso não substitui uma eventual recusa do código digitado. [Mailpit e a API da caixa de teste](https://mailpit.axllent.org/docs/api-v1/)

## A página antiga e a entrega em trânsito

Use duas sessões independentes. Duas abas comuns podem compartilhar cookies. Os cartões exibem nome e situação. Crie uma proposta com nome distinto na sessão de Lia. Quando o pedido chegar à pauta de Bia, confira no banco do exercício 1 se os dois registros têm o mesmo ID. Depois da aprovação, deixe a página de Lia aberta e faça uma consulta nova em vez de apertar o botão de aprovar de novo.

Se a resposta nova já traz o grupo, o texto antigo ficou para trás. Se a decisão está gravada e o retorno à área de encontros ainda está pendente, atualizar a página várias vezes não entrega o aviso. Procure o ID da aprovação na saída e na entrada do capítulo 11.

A entrega costuma ser rápida. Você pode perder esse intervalo mesmo com as duas janelas à vista. Se as duas consultas já concordarem, registre esse resultado. Para distinguir aplicação e confirmação, leia `before-approval-ack` em `scripts/check-approval-release.py` do capítulo 9. Ali Meetings já registra `Accepted` quando a confirmação ainda está pendente. É uma prova de reentrega. O intervalo anterior à aplicação pode passar sem aparecer na tela.

## 2. Use a sessão para navegar e a política para autorizar

A navegação mostra o link **Moderação** quando `canApprove` é verdadeiro. Isso ajuda a pessoa a encontrar as opções da conta. A rota `/administracao` também pode ser digitada diretamente. Nela, o loader chama a operação `listProposalsForModeration` com o cookie da sessão. A política do ASP.NET Core decide se a conta pode receber a fila. Uma pessoa autenticada comum vê uma mensagem de acesso recusado, sem receber a lista. [Funções de servidor no TanStack Start para Solid](https://tanstack.com/start/latest/docs/framework/solid/guide/server-functions)

```ts
const { data } = await listProposalsForModeration(readOptions())
return { status: 'ready', proposals: data } as const
```

O botão **Aprovar proposta** chama a função de servidor com o ID da proposta. Por dentro, o cliente gerado envia o `PATCH` de aprovação à API e o helper mantém o cookie e o token antiforgery do capítulo 19. A API valida novamente a permissão. Se duas pessoas tentarem aprovar a mesma proposta, a primeira decisão válida recebe `204` e uma tentativa posterior recebe `409`. O aviso no formulário orienta a pessoa a consultar a decisão já registrada. A tela deixa de oferecer a ação quando recebe o registro decidido da API.

Esse `204` registra a decisão em Administration. A publicação no catálogo depende da entrega da outbox de volta a Meetings, como nos capítulos 8 a 11. No navegador da moderadora, a fila se atualiza após o comando. No navegador de Lia, a agenda de propostas e o catálogo passam a mostrar o resultado depois que o worker aplicar a decisão. O exercício aguarda esses estados separadamente.

## Exercício 1 · Suba a etapa e prepare a moderação

Continue em `mymeetings-livro` com os arquivos do capítulo 19. Baixe o [anexo incremental do capítulo 20](arquivos/mymeetings-capitulo-20-cadastro-e-moderacao.tar.gz) ao lado de `MyMeetings.slnx`. Use Docker Compose V2, Bash. As portas serão escolhidas pelo Docker para este ensaio. O pacote altera o frontend e os testes. O Dockerfile do capítulo 19 continua regenerando o cliente e conferindo o TypeScript durante o build.

```bash
COMPOSE_PROJECT_NAME="mymeetings-cap20-ensaio-$(./m hex 5)" || exit 1
export COMPOSE_PROJECT_NAME
export COMPOSE_FILE=compose.yaml:compose.web.yaml
export MYMEETINGS_HTTP_PORT=0
export MYMEETINGS_MAIL_PORT=0
export MYMEETINGS_WEB_PORT=0
export MYMEETINGS_WORKER_MODE=all
export MYMEETINGS_SUBSCRIPTION_WORKER_MODE=all

./m tar -tzf mymeetings-capitulo-20-cadastro-e-moderacao.tar.gz
./m tar -xzf mymeetings-capitulo-20-cadastro-e-moderacao.tar.gz
docker compose up -d --build web

WEB_URL="http://$(docker compose port web 3000)"
MAIL_URL="http://$(docker compose port mail 8025)"
./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 --max-time 6 "$WEB_URL/entrar" -o /dev/null
printf 'Interface %s\nMailpit %s\n' "$WEB_URL" "$MAIL_URL"

MODERATOR_EMAIL="moderacao-$(./m hex 6)@example.test"
MODERATOR_PASSWORD="Lab!Aa7_$(./m hex 14)"
printf '%s\n' "$MODERATOR_PASSWORD" |
  docker compose exec -T api dotnet MyMeetings.Api.dll provision-admin "$MODERATOR_EMAIL"
```

O comando de operador prepara a conta de moderação no banco descartável. A senha segue pela entrada padrão. No exercício, as variáveis são passadas apenas ao container do navegador e servem para entrar pela interface. Use contas distintas para observar que a autorização depende da sessão que fez a chamada.

Para a conferência manual com duas sessões, use o terminal em que definiu `COMPOSE_PROJECT_NAME`. Depois de enviar a proposta, procure a linha com o nome escolhido. `LEFT JOIN` deixa visível a linha de Meetings mesmo enquanto a pauta aguarda a entrega.

```bash
docker compose exec -T postgres psql -X -U mymeetings -d mymeetings -c '
  SELECT p.name, p.id AS pedido, a.id AS pauta, p.status_code, a.status_code
  FROM meetings.meetinggroupproposals AS p
  LEFT JOIN administration.meetinggroupproposals AS a ON a.id = p.id
  ORDER BY p.proposed_at;'
```

Se a coluna `pauta` estiver vazia, aguarde a entrega e consulte de novo. Repita a leitura depois da aprovação para acompanhar a volta da decisão.

## Exercício 2 · Teste o fluxo no Chromium

```bash
docker compose run --no-deps --build --rm \
  -e MYMEETINGS_TEST_MODERATOR_EMAIL="$MODERATOR_EMAIL" \
  -e MYMEETINGS_TEST_MODERATOR_PASSWORD="$MODERATOR_PASSWORD" \
  playwright
```

Espere dois testes. O primeiro fluxo cobre cadastro, login recusado antes da confirmação, código inválido, reenvio, confirmação, proposta e aprovação. O teste abre sessões diferentes no Chromium e confere que a proposta de Lia só se torna um grupo depois da decisão. O teste do capítulo 19 continua cobrindo cookies, SSR sem JavaScript e logout. A conta que ele usa tem uma proposta pendente, que deve ficar fora do catálogo mesmo quando outro teste já publicou um grupo.

## Exercício 3 · Leia os dois efeitos da aprovação

Compare o cartão em **Moderação** com **Minhas propostas**. O primeiro mostra a decisão registrada em Administration. O segundo mostra o estado da proposta em Meetings. No teste, procure os dois pontos em que o navegador consulta novamente depois de um evento assíncrono. Para repetir à mão, abra a interface indicada pelo Compose, crie uma conta e copie os dados da mensagem na caixa local do Mailpit.

Quando terminar, encerre o ambiente e limpe as variáveis exportadas neste capítulo. Isso devolve aos próximos exercícios os nomes de projeto e as portas padrão.

```bash
docker compose down
unset MODERATOR_EMAIL MODERATOR_PASSWORD
unset COMPOSE_PROJECT_NAME COMPOSE_FILE MYMEETINGS_HTTP_PORT MYMEETINGS_WEB_PORT MYMEETINGS_MAIL_PORT
unset MYMEETINGS_WORKER_MODE MYMEETINGS_SUBSCRIPTION_WORKER_MODE
```

No [próximo capítulo](21%20-%20Edite%20no%20Zed%20com%20hot%20reload%20no%20Docker.md), vamos preparar o Compose de desenvolvimento com hot reload na API e na interface. O objetivo é editar os arquivos no Zed e ver as mudanças sem instalar Node ou .NET na máquina.
