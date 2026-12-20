# 24. Faça um deploy de staging com Docker e HTTPS

## Mapa do capítulo

- Montar um ambiente de ensaio separado, com imagens de execução e sem hot reload.
- Aplicar as migrations com um papel próprio e executar a API com privilégios menores.
- Terminar o TLS no Caddy e manter a mesma origem para HTML, API, cookies e antiforgery.
- Subir a loja e validar a cadeia TLS com a CA local do laboratório.

## Reproduza a forma de um deploy

Até agora você precisava editar código, recarregar o processo e criar contas e produtos de exemplo rapidamente. No staging queremos praticar a sequência que vai se repetir em um ambiente publicado. Uma imagem da aplicação sai do build, um processo curto atualiza o esquema e só depois o processo que recebe tráfego sobe. Se a migration falhar, o script para. Os capítulos de desenvolvimento continuam úteis para escrever código e observar mudanças rapidamente.

Este staging roda na sua máquina. Ele usa outro projeto Compose, outra rede e outros volumes. A API roda em `Staging`, com o pagamento simulado desabilitado. O banco começa sem os produtos de demonstração. O Mailpit opcional permite ensaiar a confirmação por e-mail com mensagens fictícias. O overlay de observabilidade dos capítulos anteriores pertence à pilha de desenvolvimento. Você consegue usar os mesmos conceitos para instrumentar o staging depois, com acesso aos painéis e retenção ajustados ao ambiente.

## Atribua uma credencial a cada tarefa

Aplique o [anexo do capítulo 24](arquivos/eshop-capitulo-24.tar.gz). Ele acrescenta `compose.staging.yaml`, o script de deploy, a configuração do Caddy e a criação do papel do banco. A API passa a montar a connection string com a senha lida do arquivo fornecido pelo Compose. Nenhum container de execução precisa do SDK do .NET para atender requisições.

```bash
archive="$HOME/Downloads/eshop-capitulo-24.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
```

Na primeira inicialização do volume, a imagem do PostgreSQL cria `shop_schema` como administrador do banco do laboratório e executa o script que cria `shop_runtime`. Depois o serviço `migrate` conecta como `shop_schema` e aplica as migrations existentes. A API usa `shop_runtime` para consultar e modificar dados. Esse usuário tem acesso ao schema, às tabelas e às sequências que a loja precisa, com as permissões padrão definidas para os objetos criados pelo migrador. A implantação retira desse papel a edição do histórico de migrations e mantém a leitura usada no diagnóstico. Em um banco gerenciado, é possível atribuir a um migrador só as permissões de DDL necessárias, usando um papel de administração separado.

```sql
GRANT USAGE ON SCHEMA public TO shop_runtime;

ALTER DEFAULT PRIVILEGES IN SCHEMA public
    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO shop_runtime;
```

As permissões padrão nessa instrução valem para os objetos futuros criados por quem executou o comando. A ordem importa. O script roda no banco recém-criado e concede o acesso antes de o migrador criar as tabelas. Em volumes existentes, mudanças de privilégios precisam de uma operação explícita no banco. Na prática, separe os direitos de ler, alterar e excluir de acordo com o que cada aplicação precisa. [Privilégios padrão do PostgreSQL](https://www.postgresql.org/docs/18/sql-alterdefaultprivileges.html)

O script guarda as senhas em `.local/staging/` e o Compose monta cada arquivo em `/run/secrets` nos serviços que precisam dele. O diretório pai limita o acesso local e os arquivos permitem a leitura pelos usuários dos containers autorizados. O comando `deploy` reutiliza as senhas já criadas. O volume do PostgreSQL conserva as credenciais e os dados, então sobrescrever um arquivo não muda automaticamente a senha do banco. A pasta `.local` fica fora do Git. [Secrets no Docker Compose](https://docs.docker.com/compose/how-tos/use-secrets/)

## Use uma origem pública para o site e a API

```text
Navegador ── HTTPS ──> Caddy
                        ├─ / e /api ─────> Storefront ──> API
                        └─ /health/ready ───────────────> API
                                                          └─ dados ──> PostgreSQL
Container de migrations ─────────────────────────────────────── DDL ──> PostgreSQL
```

O Caddy escuta em `https://localhost:5443` no host e termina a conexão TLS. Ele envia o catálogo e as chamadas `/api` ao storefront e encaminha `/health/ready` direto para a API. O storefront faz SSR e repassa as chamadas da página na rede Docker, preservando os cookies. A API, o storefront e o PostgreSQL têm portas internas. A interface de captura do Mailpit, quando ligada, também fica restrita ao loopback.

Mesmo depois de uma conexão HTTPS chegar ao Caddy, o Kestrel recebe HTTP na rede interna. A configuração `Shop:HttpsTerminatedAtGateway` informa ao ASP.NET Core que a topologia do laboratório usa TLS na borda. A API exige que a origem configurada seja HTTPS e trata o esquema como HTTPS antes de autenticar ou gerar o cookie antiforgery. Essa opção pressupõe que todo tráfego externo entre pelo gateway. Se trocar a topologia, configure proxies confiáveis de acordo com o novo caminho. O rate limit da API neste laboratório usa o endereço do par direto e agrega requisições que chegam pelo mesmo relay. [Proxies no ASP.NET Core](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer) · [HTTPS local no Caddy](https://caddyserver.com/docs/automatic-https#local-https)

## Exercícios

### 1. Suba as imagens e observe a ordem do deploy

Com Docker e Compose disponíveis, execute na raiz da loja. Em um terminal em que você definiu `COMPOSE_PROJECT_NAME` para o ambiente anterior, execute primeiro `unset COMPOSE_PROJECT_NAME` ou exporte outro nome, por exemplo `export COMPOSE_PROJECT_NAME=balcao-ensaio`. Faça essa escolha em um terminal separado. O nome isola os volumes e as imagens. Mantenha esse terminal para o capítulo 25.

```bash
bash scripts/staging.sh deploy
docker compose -f compose.staging.yaml ps
```

Observe o PostgreSQL saudável, a execução curta de `migrate` e a entrada da API, do storefront e do Caddy. `ps` mostra os serviços que ficaram ativos. A migration já terminou e o container curto foi removido. Confira a coluna de portas publicadas. Se `5443` estiver ocupada, exporte, por exemplo, `STAGING_HTTPS_PORT=55443` antes do deploy e use esse valor também nos exercícios. O registro da origem pública inclui essa porta.

### 2. Valide o TLS, a prontidão e o HTML entregue pelo servidor

O Caddy cria a CA e o certificado local. Copie apenas a parte pública da CA e apresente-a ao `curl` com `--cacert`. O `curl` verifica tanto a cadeia de confiança quanto o nome do host. Isso permite testar sem mudar a configuração de confiança do sistema inteiro.

```bash
(
  set -e
  cert=$(mktemp .local/staging/ca.XXXXXX)
  trap 'rm -f "$cert"' EXIT
  origin="https://${STAGING_HOST:-localhost}:${STAGING_HTTPS_PORT:-5443}"

  docker compose -f compose.staging.yaml cp \
    gateway:/data/caddy/pki/authorities/local/root.crt "$cert"
  ./m curl --cacert "$cert" -fsS --retry 20 --retry-all-errors --retry-delay 1 \
    "$origin/health/ready"
  printf '\n'
  ./m curl --cacert "$cert" -fsS "$origin/" -o .local/staging/home.html
  grep -oF 'id="catalog-title">Catálogo' .local/staging/home.html
  grep -oF 'Nenhum produto encontrado' .local/staging/home.html
)
```

Se a primeira cópia ocorrer enquanto o Caddy ainda gera a CA, execute o bloco novamente. Enquanto a API sobe, o Caddy pode devolver `502` e o `curl` repete a consulta até a prontidão. Na primeira instalação, espere `Healthy`, a marca do título e a mensagem de catálogo vazio. As duas buscas são independentes. Encontrar só o título também seria possível se a consulta falhasse. Se reutilizou um volume com produtos, troque o texto da segunda busca pelo nome de um produto que aparece na primeira página. A última leitura inspeciona HTML recebido diretamente do servidor, sem executar JavaScript. Uma página de erro do SSR pode responder com HTML também, por isso o comando procura conteúdo próprio do catálogo.

### 3. Compare os dois modos de instalar a loja

Qual processo precisa mudar tabelas? `migrate` usa `shop_schema` para aplicar mudanças. A API usa `shop_runtime` para ler e escrever dados. A vitrine pede informações à API. O Caddy apresenta o certificado, e o cliente `curl` é quem verifica o nome e a cadeia usando a autoridade local.

Faça a prova abaixo no banco de homologação da aula. Ela lê o histórico com a conta de execução e tenta criar uma tabela na mesma sessão. A transação mantém o ensaio reversível mesmo se a permissão tiver sido concedida por engano. A senha é lida dentro do serviço.

```bash
docker compose -f compose.staging.yaml exec -T database sh -ec '
  export PGPASSWORD="$(cat /run/secrets/staging_runtime_password)"
  exec psql -X -h 127.0.0.1 -U shop_runtime -d eshop
' <<'SQL'
SELECT count(*) FROM "__EFMigrationsHistory";
BEGIN;
CREATE TABLE public.prova_de_permissao (id integer);
ROLLBACK;
SQL
```

Procure uma contagem positiva e uma recusa de permissão no esquema `public`. Uma falha de conexão não prova restrição de escrita. Se aparecer `CREATE TABLE` como resultado, a conta tem poder demais. Confira os privilégios antes de prosseguir.

Compare `compose.yaml` e `compose.staging.yaml`. Identifique quem cria dados de demonstração, quem executa o DDL, por quais portas você entra e onde ficam as chaves de proteção dos cookies. Escolha uma mudança no esquema que sua próxima versão precisa e descreva a ordem em que publicaria o código e a migration se a versão anterior ainda pudesse estar atendendo tráfego.

## Confira e guarde

O staging ensaia o artefato de execução, o banco próprio e o HTTPS do lado do cliente. Mantenha a pilha em execução para automatizar a verificação no capítulo seguinte.

[Voltar ao capítulo 23](23%20-%20Teste%20de%20carga%20do%20checkout.md) · [Sumário](Sum%C3%A1rio.md) · [Ir ao capítulo 25](25%20-%20Smoke%20test%20e%20operacao%20do%20staging.md)
