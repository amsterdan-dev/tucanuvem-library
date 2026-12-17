# eShopOnWeb modernizado

Loja didática baseada no [eShopOnWeb da Microsoft](https://github.com/MicrosoftLearning/eShopOnWeb/tree/4306a451e8e376ab4c11bb68ceb894f55b3947f8). O catálogo de demonstração e as imagens foram adaptados do original, distribuído sob licença MIT.

## Laboratório da Margem com Docker Compose

Na pasta deste README, abra um terminal Bash. Isole a prova de backend com um nome único e uma chave temporária. O banco fica em memória, sem portas publicadas. O SDK recebe a origem para leitura e compila uma cópia descartável.

```bash
(
  set -e
  export COMPOSE_PROJECT_NAME="prova-eshop-on-web-$$-$RANDOM" COMPOSE_DISABLE_ENV_FILE=1
  LAB_DB_KEY=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
  export LAB_DB_KEY
  trap 'docker compose -f compose.provas.yaml down --volumes' EXIT
  docker compose -f compose.provas.yaml up -d --wait db
  docker compose -f compose.provas.yaml run --rm -T --no-deps tests
)
```

`--wait` aguarda o banco. `--no-deps` inicia apenas o executor. `-T` dispensa terminal interativo. O subshell limita as variáveis e executa a limpeza mesmo em caso de erro. O script respeita os lockfiles e testa em Release. Cada fixture usa seu próprio banco. A interface tem provas separadas. Confira os totais e o código de saída antes de avançar. Para repetir a sequência, use `./m test`.

Para exercitar a interface, rode `bash scripts/test-web.sh`. A prova sobe serviços em rede privada, espera a prontidão e usa Chromium para simular um cliente. Confira o resultado dos cenários e o encerramento dos serviços. O atalho equivalente é `./m web`. Leia o script para identificar a preparação dos dados e a limpeza. Não é preciso instalar navegador ou SDK na máquina.

Para explorar a CLI, monte a pasta para escrita com seu usuário. As mudanças permanecem na máquina. Execute um comando ou abra uma sessão.

```bash
docker run --rm -i --user "$(id -u):$(id -g)" -v "$PWD:/work" -w /work \
  -e HOME=/tmp/home -e DOTNET_CLI_HOME=/tmp/home mcr.microsoft.com/dotnet/sdk:10.0.405 dotnet --version
docker run --rm -it --user "$(id -u):$(id -g)" -v "$PWD:/work" -w /work \
  -e HOME=/tmp/home -e DOTNET_CLI_HOME=/tmp/home mcr.microsoft.com/dotnet/sdk:10.0.405 bash
```

O primeiro mostra a versão do SDK. O segundo mantém entrada e terminal ativos até `exit`. Os atalhos são `./m dotnet --version` e `./m shell`. Substitua `--version` pelos argumentos da CLI que queira aprender. `./m help` lista as opções. A rede das provas só existe durante `./m test`.

## Rodar a loja

Para desenvolver, use Docker com Compose e OpenSSL. O Node.js e o SDK .NET ficam nos containers.

```bash
./scripts/setup-local.sh --watch
```

O Compose Watch sincroniza os arquivos salvos com os containers. O Vite atualiza a interface no navegador. O `dotnet watch` aplica alterações compatíveis à API em execução e reinicia o processo automaticamente quando a alteração exige recompilação. As novas respostas da API aparecem na próxima requisição, por exemplo ao navegar ou recarregar a página. Mantenha esse terminal aberto enquanto edita e use Ctrl+C para parar. Mudanças nos manifests e lockfiles de dependências reconstroem a imagem do serviço afetado. Para rodar o build e deixar a loja em segundo plano, use `./scripts/setup-local.sh`.

Fora dos containers, os comandos de build e teste usam o .NET SDK 10.0.405 ou o SDK 10.0 mais recente, Node.js 24 LTS e npm.

O script cria um `.env` ignorado pelo Git se ainda não existir, com uma senha aleatória para PostgreSQL. O Compose aplica as migrações em um serviço de inicialização, sem depender do processo HTTP. Também carrega doze produtos em um banco de desenvolvimento vazio. Os dois endereços ficam disponíveis na interface local.

| Serviço | Endereço |
| --- | --- |
| Loja | [http://127.0.0.1:5110](http://127.0.0.1:5110) |
| Caixa de e-mail para testes | [http://127.0.0.1:8026](http://127.0.0.1:8026) |

Crie uma conta na loja, abra o e-mail de confirmação no Mailpit e siga as etapas de carrinho e entrega. A opção **Simular pagamento** muda o estado do pedido de teste. O simulador é habilitado no Compose de desenvolvimento.

A instância usa um volume PostgreSQL próprio. O código e o banco de demonstração originais permanecem na versão de referência. Os pedidos produzidos pelos testes pertencem exclusivamente aos ambientes de teste.

### Administrar o catálogo

Confirme o e-mail de uma conta registrada. Em um terminal Bash, rode o comando de provisionamento abaixo com o e-mail da sua conta. A senha, lida sem eco, só é usada se o comando precisar criar a conta. A variável vai para o processo sem aparecer nos argumentos do comando; use uma senha diferente da sua conta pessoal se quiser criar uma conta exclusiva de administração.

```bash
read -r -p 'E-mail do administrador: ' Bootstrap__AdminEmail
read -r -s -p 'Senha: ' Bootstrap__AdminPassword
printf '\n'
export Bootstrap__AdminEmail Bootstrap__AdminPassword
docker compose run --rm -T --no-deps -e Bootstrap__AdminEmail -e Bootstrap__AdminPassword \
  --entrypoint dotnet init Shop.Api.dll bootstrap-admin
unset Bootstrap__AdminEmail Bootstrap__AdminPassword
```

Entre na conta, abra **Verificação em duas etapas** e confirme sua senha. Cadastre a chave no autenticador, confirme o código e guarde os códigos de recuperação. Saia e entre usando o código do autenticador. A API verifica a função `CatalogAdmin` e a confirmação do segundo fator em cada acesso administrativo.

## Arquitetura

O mesmo repositório contém a solução .NET e o workspace npm. A solução `Shop.slnx` organiza os projetos C# e `Directory.Packages.props` concentra as versões NuGet. O npm usa um único lockfile para a interface e os testes Playwright.

| Pasta | Responsabilidade |
| --- | --- |
| `src/Shop.Domain` | Entidades e regras sem dependência de ASP.NET, EF Core ou da interface |
| `src/Shop.Application/Checkout` | Caso de uso de checkout e porta de persistência, sem dependência de EF Core ou HTTP |
| `src/Shop.Api/Accounts` | Contas, cookies, confirmação de e-mail, recuperação de senha e MFA com ASP.NET Core Identity |
| `src/Shop.Api/Catalog` | Catálogo público, administração e operações de estoque |
| `src/Shop.Api/Ordering` | Carrinho, checkout, pedidos, expiração e pagamento simulado |
| `src/Shop.Api/Persistence` | EF Core, PostgreSQL, migrações e inicialização |
| `src/Shop.Api/Notifications` | Outbox, worker e transporte SMTP |
| `ops` | Observabilidade local e infraestrutura de staging |
| `apps/storefront` | TanStack Start com SolidJS, SSR, layouts e cliente gerado |
| `contracts` | Contrato OpenAPI exportado do backend |
| `tests` | Testes de domínio, integração PostgreSQL e navegador |

```mermaid
flowchart LR
    Browser[Navegador] -->|HTML e API da mesma origem| Web[TanStack Start e SolidJS]
    Web -->|OpenAPI e cookie de sessão| Api[ASP.NET Core]
    Api --> Identity[Contas]
    Api --> Catalog[Catálogo]
    Api --> Orders[Pedidos]
    Orders -->|reserva na mesma transação| Catalog
    Identity --> Db[(PostgreSQL)]
    Catalog --> Db
    Orders --> Db
```

O navegador envia as mutações para `/api/*` na mesma origem. O servidor TanStack encaminha a requisição para a API interna e devolve os cookies. Para renderizar uma página, o próprio servidor TanStack usa o cliente gerado e encaminha o cookie do visitante ao ASP.NET. As rotas de pedidos consultam o comprador autenticado no servidor. Requisições que alteram dados validam o token antiforgery.

No checkout, um lock transacional do PostgreSQL serializa operações do mesmo carrinho. O Catálogo baixa o estoque em ordem de ID com um `UPDATE` condicional. Na mesma transação, Pedidos grava o preço de cada item e consome o carrinho. Uma chave por comprador identifica a tentativa. Se faltar um item, a transação desfaz as reservas anteriores. Pedidos sem pagamento expiram após 30 minutos e uma rotina libera as unidades. A mesma transação protege contra liberação duplicada em caso de cancelamento. A aba mantém só a chave da tentativa, por conta. Depois de recarregar, a interface consulta a tentativa com o comprador autenticado e retorna ao pedido existente.

O checkout usa a porta `ICheckoutStore`. O adaptador EF Core em `Persistence` abre a transação PostgreSQL, serializa o carrinho e confirma a escrita quando o caso de uso conclui. No staging, Caddy informa o endereço do cliente ao TanStack e a API aceita o endereço encaminhado somente do storefront configurado. Assim as operações de conta usam o limite do cliente mesmo atrás do gateway.

## Contrato e testes

Para atualizar o cliente depois de alterar endpoints ou DTOs, instale as dependências npm e gere o contrato novamente. Inclua o JSON e o TypeScript gerado na mesma alteração.

```bash
npm ci
dotnet build Shop.slnx -c Release
./scripts/export-contract.sh
npm run check
npm run build
```

Para aplicar uma migration em um banco, forneça `ConnectionStrings__Shop` e execute a tarefa `migrate`. Para criar outra migration durante o desenvolvimento, use a ferramenta EF Core da solução.

```bash
dotnet tool restore
dotnet ef migrations add NomeDaMudanca --project src/Shop.Api --output-dir Persistence/Migrations
```

No executor nativo, os testes .NET iniciam um PostgreSQL 18.7 descartável via Testcontainers. O Playwright usa a loja renderizada pelo build, via Compose, e recebe os links de cadastro e de redefinição de senha no Mailpit.

```bash
dotnet test Shop.slnx -c Release
npx playwright install chromium
npm run test:e2e
```

## Contrato e carga

O oasdiff compara a revisão com o OpenAPI da branch de destino ao revisar um pull request. O teste abaixo compara dois contratos iguais e depois verifica se o detector rejeita a remoção da consulta de pedidos. Use o mesmo comando para comparar contratos que já tenham sido distribuídos a consumidores.

```bash
./tests/contract/check-breaking-change.sh
./scripts/check-contract.sh /caminho/contrato-anterior.json contracts/openapi.json
```

O k6 exercita catálogo, carrinho, reserva e cancelamento com cinco compradores. Ele exige 20 reservas concluídas, mede o p95 do checkout e confere se o saldo final voltou ao valor inicial. Os limites do roteiro são para esse laboratório. Faça a execução em outro projeto Compose para manter os pedidos de carga separados.

```bash
export COMPOSE_PROJECT_NAME=eshop-load ESHOP_WEB_PORT=5113 ESHOP_MAIL_PORT=8029
./scripts/setup-local.sh
curl -fsS --retry 30 --retry-all-errors --retry-delay 2 http://127.0.0.1:5113/api/catalog > /dev/null
docker compose -f compose.yaml -f compose.load.yaml run --rm --no-deps k6
docker compose down
unset COMPOSE_PROJECT_NAME ESHOP_WEB_PORT ESHOP_MAIL_PORT
```

## Grafana e confirmação de pagamento

```bash
./scripts/setup-local.sh --observe
```

O modo de observabilidade também pode ser combinado com `--watch`. Abra o [painel de checkout](http://127.0.0.1:3035/d/eshop-checkout) depois de fazer uma compra. O Collector envia os traces ao Tempo e expõe métricas para o Prometheus. No Grafana Explore, selecione a fonte Tempo e procure por `{ resource.service.name = "eshop-api" && name = "checkout" }` para abrir os spans de reserva.

A confirmação do pagamento grava a mensagem na outbox na mesma transação que marca o pedido como pago. O worker usa um lease persistente para dividir o trabalho. Se o SMTP ficar indisponível, ele agenda outra tentativa. Uma tentativa repetida de pagamento mantém uma única mensagem por pedido. O envio é **pelo menos uma vez**. Se o SMTP aceitar a mensagem e o worker cair antes de registrar a entrega, uma nova tentativa pode gerar outra cópia, com o mesmo `Message-ID`.

Para observar a recuperação, confirme uma conta, monte um carrinho e pare o serviço `mail` no Compose de laboratório. Faça o pagamento simulado e confira o resultado `retry` no painel. Suba o `mail` de novo e acompanhe o resultado `sent` e a mensagem que chega à caixa de teste.

## Deploy em staging

```bash
./scripts/staging.sh deploy
./scripts/staging.sh smoke
```

O staging roda em [https://localhost:5443](https://localhost:5443). Ele tem volumes e banco próprios, roda com `ASPNETCORE_ENVIRONMENT=Staging` e usa as imagens compiladas da API e do frontend. O deploy aplica as migrações em uma tarefa separada, antes de subir a aplicação. A conta de runtime tem permissão para trabalhar com os dados e a conta de migração aplica as mudanças de schema. O catálogo começa vazio e o ambiente tem o simulador de pagamento desativado.

O Caddy termina o TLS e é a entrada do staging. A API fica na rede privada e usa a origem HTTPS configurada para cookies e antiforgery. O certificado local usa a CA interna do Caddy. O smoke test copia essa CA para validar o HTTPS. Para abrir a loja no navegador, confie nessa CA no perfil usado para o teste.

As senhas geradas ficam em `.local/staging/`, pasta ignorada pelo Git. O modo local usa o SMTP de teste em [localhost:8031](http://127.0.0.1:8031). Para usar SMTP autenticado, preencha `.local/staging/smtp-password` e configure `STAGING_SMTP_HOST`, `STAGING_SMTP_PORT`, `STAGING_SMTP_FROM`, `STAGING_SMTP_USER` e `STAGING_SMTP_TLS` no ambiente. Conserve os arquivos de senha e os volumes da instância entre deploys.

A CI sobe um staging isolado e verifica HTML renderizado, o endpoint de readiness e o cookie seguro do antiforgery. O Compose de staging é publicado apenas na interface local. Uma implantação em servidor exige configurar o domínio, o certificado público e o gerenciamento dos segredos daquele ambiente.

Leitura complementar: [política de suporte do .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core), [geração de OpenAPI no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi), [server routes do TanStack Start](https://tanstack.com/start/latest/docs/framework/solid/guide/server-routes) e [cliente Fetch do Orval](https://orval.dev/docs/guides/fetch/).

## Livro

Veja os [checkpoints do segundo livro](docs/checkpoints-do-livro.md) para seguir a construção em uma cópia separada do repositório.
