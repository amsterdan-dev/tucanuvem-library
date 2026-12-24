# 19. Gere o cliente TypeScript e renderize a primeira interface

Rui desligou o JavaScript do navegador e ainda consegue ler a página de entrada. Quem preparou o texto que chegou até ele? E de quem será a lista quando Lia entrar em outra aba?

## Mapa do capítulo

- Gerar tipos e chamadas HTTP com Orval a partir do contrato do capítulo 18.
- Separar a interface SolidJS, as funções de servidor e o transporte até a API.
- Encaminhar os cookies e o token antiforgery sem expor a sessão ao código do navegador.
- Renderizar o catálogo e as propostas no servidor com TanStack Start.
- Rodar o fluxo de login, proposta e logout com Chromium no Docker e conferir o HTML sem JavaScript.

## Do contrato à tela que faz uma proposta

No [capítulo 18](18%20-%20Formalize%20o%20contrato%20HTTP%20com%20OpenAPI.md), provamos que a API descreve e executa o mesmo fluxo. Agora vamos usar esse JSON para construir a primeira interface. Ela tem uma página de entrada, a lista de propostas com um formulário e o catálogo de grupos. Para testar a interface, o roteiro prepara uma conta pela API e confirma seu e-mail no Mailpit. As telas de cadastro e moderação entram na próxima etapa.

![Diagrama C4 desta edição com o navegador, o servidor web TanStack Start e SolidJS, a API .NET e os serviços do laboratório.](imagens/c4-containers-atual.png)

*Figura 1. Diagrama da stack desta edição, adaptado do C4 original de Kamil Grzybek.*

Quando Lia visita `/propostas`, o navegador chama o servidor web. Durante a renderização inicial, o TanStack Start lê a sessão e busca as propostas antes de enviar o HTML. Depois da hidratação, as interações usam as funções de servidor do TanStack Start. Tanto no SSR quanto na navegação, quem chama a API .NET é o processo web. Dentro do Compose ele usa `http://api:8080`. O navegador usa apenas a origem do site. Assim a aplicação web controla o transporte, enquanto a API preserva as decisões sobre sessão, autoria e proposta. [Modelo de execução do TanStack Start para Solid](https://tanstack.com/start/latest/docs/framework/solid/guide/execution-model)

## 1. Gere o cliente a partir do contrato

`apps/web/orval.config.ts` aponta para `contracts/mymeetings.openapi.json`. O Orval lê `operationId`, parâmetros, schemas e códigos de resposta, e gera `src/api/generated.ts`. A operação `createMeetingGroupProposal` ganha o tipo da proposta e uma função que monta o método, a URL e o corpo. Se o nome de operação mudar, o gerador pode mudar o nome da função. Se a API passar a exigir um campo, o compilador pode avisar nas chamadas afetadas depois da regeneração. [Cliente Fetch no Orval](https://orval.dev/docs/guides/fetch/)

```ts
output: {
  target: './src/api/generated.ts',
  client: 'fetch',
  override: {
    fetch: { forceSuccessResponse: true },
    mutator: { path: './src/api/http.server.ts', name: 'meetingsFetch' },
  },
},
```

O *mutator* é a função de transporte que injetamos no cliente. `meetingsFetch` resolve a origem interna, chama `fetch`, transforma recusas HTTP em um `ApiError` e devolve o status, os dados e os headers. Manter os headers é importante para receber `Set-Cookie`. Uma resposta `204` tem corpo vazio, então o transporte só chama `json()` nas respostas de sucesso que trazem dados. O gerador conhece a forma das operações. As opções de rede, cookies e tempo limite pertencem à execução. [Configuração Fetch e *mutators* no Orval](https://orval.dev/docs/reference/configuration/output/#overridefetch)

O frontend fica em `apps/web`, com seu `package.json` e seu lockfile. A solução .NET continua na raiz. O Docker usa alvos diferentes para gerar cliente, compilar o servidor web e rodar o Chromium. O build compara o arquivo gerado com a saída reproduzida a partir do contrato. Se o contrato mudar, a equipe consegue mudar o cliente e o código que o usa no mesmo conjunto de alterações.

## 2. Passe sessão e antiforgery pela fronteira SSR

`src/api/session.server.ts` começa com os cookies que o navegador enviou ao servidor web. Ele seleciona os cookies de sessão e antiforgery do MyMeetings para a chamada interna. Nas leituras, `readOptions` também marca a resposta como `private, no-store`, porque a proposta de uma conta não deve aparecer no cache de outra. A página consegue renderizar o ID e o estado de uma proposta, mas a operação que transmite os cookies roda no servidor.

Nas escritas, `writeWithCsrf` faz duas chamadas internas. Primeiro pede o token a `/api/userAccess/csrf` usando os cookies disponíveis naquele momento. Depois chama a operação desejada com os cookies e o header `X-CSRF-TOKEN`. A obtenção do token pode emitir um cookie novo. Isso importa no primeiro login, pois o navegador só recebe os novos cookies quando a função de servidor termina. O helper usa a diferença imediatamente para montar a segunda chamada dentro do mesmo pedido.

```ts
const cookies = incomingCookies()
const csrf = await getCsrfToken({ headers: upstreamHeaders(cookies) })
relayCookies(csrf.headers, cookies)
const headers = upstreamHeaders(cookies)
headers.set('X-CSRF-TOKEN', csrf.data.token)
const response = await operation({ headers })
relayCookies(response.headers, cookies)
```

`relayCookies` lê cada `Set-Cookie` da API e o anexa à resposta web com `appendResponseHeader`. O servidor mantém os atributos emitidos pela API, inclusive `HttpOnly`. No login, a mesma resposta web pode entregar o cookie antiforgery e o cookie de sessão. No logout, ela repassa a instrução de expirar a sessão. O token da API volta a ser buscado nas escritas realizadas após entrar, já associado à conta autenticada. [Resposta de servidor no TanStack Start para Solid](https://tanstack.com/start/latest/docs/framework/solid/guide/server-entry-point) · [Proteção antiforgery no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0)

Há uma verificação em cada lado. No navegador, a função de servidor do TanStack Start recebe apenas pedidos da mesma origem, protegidos por `createCsrfMiddleware`. Na chamada interna, o ASP.NET Core valida a sessão e o par formado pelo cookie e pelo token antiforgery. Como o servidor web consegue buscar um token por conta própria, a proteção de origem **no servidor web** também é necessária. [Proteção de origem das funções de servidor](https://tanstack.com/start/latest/docs/framework/solid/guide/server-functions#same-origin-requests)

## 3. Use funções de servidor no SolidJS

A rota raiz chama `loadSession` para preparar a navegação. A página `propostas` pede `loadMyProposals` no loader, então o HTML inicial já pode carregar a lista. O formulário chama `submitProposal`. Quando a API aceita, a interface invalida o loader e lê o estado atualizado. A validação definitiva continua no backend. Os componentes Solid usam sinais para indicar envio, erro e conclusão do pedido. [Funções de servidor no TanStack Start para Solid](https://tanstack.com/start/latest/docs/framework/solid/guide/server-functions)

Observe no teste a diferença entre carregar HTML e interagir com a página. Com JavaScript habilitado, o Chromium preenche e envia o formulário. Depois outro contexto de navegador usa o mesmo estado de sessão e abre `/propostas` com JavaScript desabilitado. A proposta continua visível porque chegou no HTML da resposta, antes de qualquer hidratação. A permissão foi verificada pela API em ambos os casos.

## Exercício 1 · Regere o cliente dentro do Docker

Continue na pasta `mymeetings-livro` com os arquivos do capítulo 18. Esboce uma função chamada `loadMyProposals`. Ela deve ler a sessão do pedido que está sendo atendido, consultar apenas as propostas dessa conta e devolver os dados para a página. Onde você usaria o endereço interno da API?

Baixe o [anexo incremental do capítulo 19](arquivos/mymeetings-capitulo-19-cliente-ssr.tar.gz) ao lado de `MyMeetings.slnx`. Use o mesmo Bash para os três blocos, com Docker com Compose e `cmp`. As ferramentas JavaScript e o navegador ficam dentro dos containers.

```bash
COMPOSE_PROJECT_NAME="mymeetings-cap19-ensaio-$(./m hex 5)" || exit 1
export COMPOSE_PROJECT_NAME
export COMPOSE_FILE=compose.yaml:compose.web.yaml
export MYMEETINGS_HTTP_PORT=0
export MYMEETINGS_MAIL_PORT=0
export MYMEETINGS_WEB_PORT=0
export MYMEETINGS_WORKER_MODE=all
export MYMEETINGS_SUBSCRIPTION_WORKER_MODE=all

./m tar -tzf mymeetings-capitulo-19-cliente-ssr.tar.gz
./m tar -xzf mymeetings-capitulo-19-cliente-ssr.tar.gz

docker compose build web-tools
GERADO="$(mktemp)"
docker compose run -T --rm --no-deps web-tools sh -ec \
  'npm run generate:client >&2; cat src/api/generated.ts' > "$GERADO"
cmp apps/web/src/api/generated.ts "$GERADO"
```

Se `cmp` termina sem saída, o cliente que o gerador acabou de produzir tem os mesmos bytes do cliente no anexo. Para o exercício normal, mantenha o arquivo que veio com a aula.

Se você mudou o contrato de propósito, primeiro exporte o JSON na etapa do capítulo 18 em que `compose.openapi.yaml` está ativo. Use `./m lab scripts/export-openapi.py` sem `--check` e revise a mudança do JSON. Depois repita a construção de `web-tools` e a geração acima. A compilação da imagem precisa ler o novo contrato. Um `cmp` diferente é esperado se a mudança atingiu o cliente. Nunca copie a saída de uma geração que falhou. Com a geração concluída, confira `diff -u apps/web/src/api/generated.ts "$GERADO"`. Somente se as diferenças forem as esperadas, aplique `cp "$GERADO" apps/web/src/api/generated.ts` antes de adaptar os consumidores. A redireção escreve no computador, pois o contêiner que gerou o código é descartável. O alvo `web` roda a mesma comparação durante a compilação.

## Siga o caminho de uma leitura

Antes de ligar o formulário, desenhe o retorno de uma consulta. O navegador pede a página. O servidor da interface recebe aquele pedido, obtém os dados de sessão e chama a API pelo nome do serviço na rede interna. Com os dados de volta, prepara o HTML. É por isso que o navegador consegue ler o primeiro conteúdo sem executar o código que torna os botões interativos.

Encontre `loadMyProposals` em `apps/web/src/api/functions.ts`. Tente escrever o corpo em uma cópia, usando `listMyMeetingGroupProposals`, `readOptions()` e o campo `data`. Depois compare. Por que ler as opções a cada pedido? Reaproveitar as da primeira chamada poderia mostrar os pedidos de Lia na sessão de Rui.

Se a operação nem existe nos tipos, compare o contrato e a geração. Se a API responde `401`, investigue o encaminhamento da sessão. Se responde com os dados certos mas o HTML vem vazio, acompanhe o retorno da função até a página. São três investigações com pontos de partida diferentes.

## Exercício 2 · Suba a interface e teste a sessão

```bash
docker compose up -d --build web
WEB_URL="http://$(docker compose port web 3000)"
./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 --max-time 6 "$WEB_URL/entrar" -o /dev/null
printf '%s\n' "$WEB_URL"
docker compose run --build --rm playwright
```

O Playwright confirma a conta no Mailpit. No Chromium ele testa senha incorreta, entra em uma sessão limpa, confere os cookies emitidos e envia uma proposta. O teste também verifica que uma chamada à função de servidor com origem de fora é recusada. A lista da conta precisa mostrar a proposta no HTML do SSR, inclusive no navegador sem JavaScript. Por último o teste sai da conta e volta a acessar `/propostas` para confirmar o redirecionamento para `/entrar`.

## Exercício 3 · Leia a divisão de responsabilidades no código

Abra `functions.ts`, `session.server.ts` e `http.server.ts`. Siga o clique **Enviar proposta**. Localize onde o código passa da interface ao servidor, onde busca o token e onde monta a requisição interna. Depois veja como o loader se atualiza após o envio. Quando terminar, encerre o ambiente e remova o arquivo temporário da geração.

```bash
docker compose down
rm -f "$GERADO"
```

No [próximo capítulo](20%20-%20Cadastre%2C%20confirme%20e%20aprove%20pelo%20navegador.md), vamos completar as telas de cadastro e confirmação de e-mail e a fila de moderação, para acompanhar desde a criação da conta até o grupo no catálogo pelo navegador.
