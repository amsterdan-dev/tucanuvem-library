# eShopOnWeb modernizado

Loja didática baseada no [eShopOnWeb da Microsoft](https://github.com/MicrosoftLearning/eShopOnWeb/tree/4306a451e8e376ab4c11bb68ceb894f55b3947f8). O catálogo de demonstração e as imagens foram adaptados do original, distribuído sob licença MIT.

## Laboratório da Tucanuvem com Docker Compose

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
  -e HOME=/work/.local/tools -e DOTNET_CLI_HOME=/work/.local/tools mcr.microsoft.com/dotnet/sdk:10.0.405 dotnet --version
docker run --rm -it --user "$(id -u):$(id -g)" -v "$PWD:/work" -w /work \
  -e HOME=/work/.local/tools -e DOTNET_CLI_HOME=/work/.local/tools mcr.microsoft.com/dotnet/sdk:10.0.405 bash
```

O primeiro mostra a versão do SDK. O segundo mantém entrada e terminal ativos até `exit`. Os atalhos são `./m dotnet --version` e `./m shell`. Substitua `--version` pelos argumentos da CLI que queira aprender. `./m help` lista as opções. A rede das provas só existe durante `./m test`.

## Rodar a loja

Use um editor, Bash com os utilitários básicos do sistema e Docker com Compose v2 recente. O SDK, Node, npm, o cliente HTTP e o gerador de senhas rodam nos contêineres. No terminal da máquina, comece vendo como a preparação e a subida se separam.

```bash
bash scripts/setup-local.sh --prepare &&
  docker compose --env-file .env -f compose.yaml up --build -d
```

O [preparador](scripts/setup-local.sh) pede a [um contêiner sem rede](scripts/local-key.sh) 24 bytes aleatórios. Valida os 48 caracteres hexadecimais antes de criar o arquivo com acesso restrito. A opção `--prepare` confere o Compose sem iniciar serviços. Se a geração falhar, repita depois de corrigir o Docker. Se já existir um `.env` com senha vazia, guarde o arquivo e recupere a senha do volume original. Só numa instalação realmente nova, sem banco existente, renomeie o arquivo defeituoso, execute a preparação e restaure as demais opções. A senha de um volume inicializado não muda ao editar um arquivo.

Se o terminal já tiver `POSTGRES_PASSWORD`, o preparador para antes de criar o arquivo. O Compose dá prioridade à variável do terminal. Em um terminal exclusivo para o laboratório, execute `unset POSTGRES_PASSWORD` e repita a preparação. Preserve o `.env` que inicializou o volume. Essa operação só remove a variável da sessão atual. Use o mesmo terminal para os exercícios e deixe `COMPOSE_ENV_FILES` e `COMPOSE_DISABLE_ENV_FILE` sem definição. Assim os comandos diretos do Compose também leem o arquivo local.

O comando `up` compila a loja, espera o banco e aplica as migrations. Para repetir os dois passos, use `./m up`. Para desenvolver, em vez da segunda linha, rode `docker compose --env-file .env -f compose.yaml -f compose.dev.yaml up --build --watch`. A forma curta é `./m up --watch`. O script abaixo continua disponível.

```bash
./scripts/setup-local.sh --watch
```

O Compose Watch sincroniza os arquivos salvos com os containers. O Vite atualiza a interface no navegador. O `dotnet watch` aplica alterações compatíveis à API em execução e reinicia o processo automaticamente quando a alteração exige recompilação. As novas respostas da API aparecem na próxima requisição, por exemplo ao navegar ou recarregar a página. Mantenha esse terminal aberto enquanto edita e use Ctrl+C para parar. Mudanças nos manifests e lockfiles de dependências reconstroem a imagem do serviço afetado. Para rodar o build e deixar a loja em segundo plano, use `./scripts/setup-local.sh`.

Para isolar duas cópias, escolha **antes de subir** um nome de projeto e portas livres em cada terminal. Por exemplo, `export COMPOSE_PROJECT_NAME=loja-ana ESHOP_WEB_PORT=5113 ESHOP_MAIL_PORT=8029`. As portas do painel também podem ser alteradas com `ESHOP_GRAFANA_PORT`, `ESHOP_TEMPO_PORT` e `ESHOP_PROMETHEUS_PORT`. Conserve o nome e o arquivo de senha ao retomar. Uma segunda cópia precisa de uma pasta própria. Use também um perfil de navegador separado por loja. Duas abas no mesmo perfil podem compartilhar cookies de um mesmo host, mesmo com portas diferentes. Essa precaução também vale para a homologação local.

`docker compose stop` pausa os serviços. `docker compose start` os retoma. Para remover os contêineres mantendo os dados, use `docker compose -f compose.yaml -f compose.observability.yaml down` ou `./m down`. Suba de novo e confira um saldo que você modificou. Para começar do zero, prefira uma pasta e um nome novos. A opção `--volumes` em `down` apaga os dados daquele projeto. Reserve-a para laboratórios descartáveis. Se faltarem faixas de rede, encerre o seu ensaio anterior antes do próximo.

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

A vitrine espera as gravações iniciadas nesta aba antes de ler o carrinho, entrar na conta ou abrir o checkout. Na confirmação, envia também o nome visto pelo comprador. A API compara esse nome com o valor atual no catálogo. Clientes antigos que omitem o campo continuam confirmando apenas identificador, quantidade e preço. Se outra aba mudar o estado do pedido, uma resposta 409 faz a vitrine reler a situação e conservar o aviso.

A varredura de reservas usa um único horário de corte. Avança em páginas de 100 por data de criação e identificador, mesmo que o primeiro lote inteiro falhe na devolução. Cada tentativa mantém sua própria transação. O próximo ciclo volta a tentar os pedidos ainda pendentes. Na suíte, desligamos o temporizador e chamamos a varredura explicitamente. Uma devolução pode elevar o saldo acima do limite de reposição de um milhão. Nesse caso, a administração permite conservar ou reduzir o saldo enquanto edita o produto.

O checkout usa a porta `ICheckoutStore`. O adaptador EF Core em `Persistence` abre a transação PostgreSQL, serializa o carrinho e confirma a escrita quando o caso de uso conclui. No staging, Caddy informa o endereço do cliente ao TanStack e a API aceita o endereço encaminhado somente do storefront configurado. Assim as operações de conta usam o limite do cliente mesmo atrás do gateway.

## Contrato e testes

Uma mudança em uma rota pode compilar em C# e ainda deixar a vitrine chamando o endereço antigo. Para acompanhar o caminho da API ao cliente, trabalhe na raiz da loja em Bash. Primeiro, obtenha a descrição da API em um contêiner do SDK. Depois, rode o gerador TypeScript com Node.

```bash
docker run --rm -i --user "$(id -u):$(id -g)" -v "$PWD:/work" -w /work \
  -e HOME=/work/.local/tools -e DOTNET_CLI_HOME=/work/.local/tools \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash scripts/read-openapi.sh
docker run --rm -i --user "$(id -u):$(id -g)" -v "$PWD:/work" -w /work \
  -e HOME=/work/.local/tools node:24-bookworm-slim npm ci --no-audit --no-fund
docker run --rm -i --user "$(id -u):$(id -g)" -v "$PWD:/work" -w /work \
  -e HOME=/work/.local/tools node:24-bookworm-slim npm run generate:client
```

O [primeiro script](scripts/read-openapi.sh) restaura versões travadas, compila e abre a API em `Testing` apenas no contêiner. O endereço do banco é um valor de configuração para gerar o contrato. O download interno termina antes da cópia para `contracts/openapi.json`. O npm instala o lockfile e o Orval usa `apps/storefront/orval.config.ts` para gerar `apps/storefront/src/api/generated.ts`. Conserve os dois resultados na mesma alteração. Para repetir a sequência, use `./m client`. Substitua `npm run generate:client` na última linha por `npm run build` e depois `npm run check`. Os atalhos são `./m npm run build` e `./m npm run check`. O build gera a árvore de rotas antes da conferência de tipos. Experimente mudar o caminho de uma rota em uma cópia. Confira se o novo caminho aparece nos dois arquivos e o anterior desaparece. A prova de compatibilidade abaixo detecta o custo para clientes antigos.

Para criar uma migration, o EF precisa construir o modelo. No terminal da máquina, execute o SDK com uma configuração de desenho, sem credenciais de acesso a dados reais.

```bash
docker run --rm -i --user "$(id -u):$(id -g)" -v "$PWD:/work" -w /work \
  -e HOME=/work/.local/tools -e DOTNET_CLI_HOME=/work/.local/tools \
  -e 'ConnectionStrings__Shop=Host=database;Database=eshop;GSS Encryption Mode=Disable' \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -ec '
    dotnet tool restore
    dotnet ef migrations add NomeDaMudanca --project src/Shop.Api --output-dir Persistence/Migrations
    dotnet ef migrations has-pending-model-changes --project src/Shop.Api'
```

Escolha o nome depois de alterar o modelo. Leia as operações geradas antes de subir a loja. A primeira linha instala a versão do manifesto, a segunda compara o modelo com a última fotografia e a terceira verifica se ainda há mudanças sem migration. Um modelo inalterado pode gerar uma migration vazia. Faça esse exercício em cópia descartável. Para executar uma linha de cada vez, troque `dotnet` por `./m dotnet`. O diretório ignorado `.local/tools` preserva os pacotes e as ferramentas entre contêineres sem misturá-los com o banco. O serviço `init` aplica as mudanças na próxima subida. Os testes de integração usam a bancada isolada descrita no início do guia.

## Contrato e carga

O oasdiff compara a revisão com o OpenAPI da branch de destino ao revisar um pull request. O teste abaixo compara dois contratos iguais e depois verifica se o detector rejeita a remoção da consulta de pedidos. Use o mesmo comando para comparar contratos que já tenham sido distribuídos a consumidores.

```bash
./tests/contract/check-breaking-change.sh
./scripts/check-contract.sh /caminho/contrato-anterior.json contracts/openapi.json
```

O k6 exercita catálogo, carrinho, reserva e cancelamento com cinco compradores. Ele exige 20 reservas concluídas, mede o p95 do checkout e confere se o saldo final voltou ao valor inicial. Os limites do roteiro são para esse laboratório. Faça a execução em outro projeto Compose para manter os pedidos de carga separados.

```bash
bash scripts/load.sh
```

O [roteiro](scripts/load.sh) escolhe um nome único, espera a vitrine responder na rede interna e executa `docker compose -f compose.yaml -f compose.provas-web.yaml -f compose.load.yaml run --rm -T --no-deps k6` nesse ambiente. Ao terminar, remove somente a bancada de carga, incluindo os volumes. Para repetir use `./m load`. O comando `./m contract` repete o teste de incompatibilidade. Para testar falha de geração, primeira partida sem OpenSSL local, repetição e senha vazia, use `bash tests/primeira-partida.sh`. O k6 compartilha a rede da vitrine e usa `http://127.0.0.1:3000`, a origem esperada no ensaio de navegador.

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
./scripts/staging.sh down
```

A primeira linha cria a homologação, a segunda a confere e a terceira encerra também o perfil do Mailpit, preservando dados. Interrompa antes de `down` para investigar. Atalhos equivalentes são `./m stage deploy`, `./m stage smoke` e `./m stage down`. Se outra instância estiver rodando, use outra pasta e, antes das três operações, escolha `export STAGING_PROJECT_NAME=loja-ana-ensaio STAGING_HTTPS_PORT=5543 STAGING_MAIL_PORT=8131`.

O staging roda em [https://localhost:5443](https://localhost:5443). Ele tem volumes e banco próprios, roda com `ASPNETCORE_ENVIRONMENT=Staging` e usa as imagens compiladas da API e do frontend. O deploy aplica as migrações em uma tarefa separada, antes de subir a aplicação. A conta de runtime tem permissão para trabalhar com os dados e a conta de migração aplica as mudanças de schema. O catálogo começa vazio e o ambiente tem o simulador de pagamento desativado.

O Caddy termina o TLS e é a entrada do staging. A API fica na rede privada e usa a origem HTTPS configurada para cookies e antiforgery. O certificado local usa a CA interna do Caddy. O [teste](scripts/smoke.sh) usa apenas o certificado público dessa CA. O cliente em Docker compartilha a rede do gateway e conecta à porta interna 8443, preservando o nome a validar e a origem HTTP. Confira também a porta publicada no navegador, pois a prova interna não atravessa o mapeamento do host. Para abrir a loja no navegador, confie nessa CA no perfil usado para o teste.

As senhas geradas ficam em `.local/staging/`, pasta ignorada pelo Git. O modo local usa o SMTP de teste em [localhost:8031](http://127.0.0.1:8031). Para usar SMTP autenticado, preencha `.local/staging/smtp-password` e configure `STAGING_SMTP_HOST`, `STAGING_SMTP_PORT`, `STAGING_SMTP_FROM`, `STAGING_SMTP_USER` e `STAGING_SMTP_TLS` no ambiente. Conserve os arquivos de senha e os volumes da instância entre deploys.

A CI sobe um staging isolado e verifica HTML renderizado, o endpoint de readiness e o cookie seguro do antiforgery. O Compose de staging é publicado apenas na interface local. Uma implantação em servidor exige configurar o domínio, o certificado público e o gerenciamento dos segredos daquele ambiente.

Leitura complementar: [política de suporte do .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core), [geração de OpenAPI no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi), [server routes do TanStack Start](https://tanstack.com/start/latest/docs/framework/solid/guide/server-routes) e [cliente Fetch do Orval](https://orval.dev/docs/guides/fetch/).

## Livro

Veja os [marcos de estudo](docs/checkpoints-do-livro.md) para distinguir o que é construído nas aulas desta referência.

## Comparação de contratos em dois SDKs

O capítulo 06 contém o programa completo de [comparação](docs/modernidade/Produto.cs) e a execução em Docker. A bancada é independente da solução. Mantenha o arquivo em sincronia com o exemplo do capítulo.
