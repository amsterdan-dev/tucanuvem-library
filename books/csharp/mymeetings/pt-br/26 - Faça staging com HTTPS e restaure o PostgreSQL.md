# 26. Faça staging com HTTPS e restaure o PostgreSQL

O grupo de Lia já existia quando a equipe guardou uma cópia do banco. O pedido de Rui chegou depois. A nova versão do site parou de abrir. Se voltarmos à versão anterior, o que acontece ao pedido de Rui?

## Mapa do capítulo

- Subir um staging local com Caddy, HTTPS e imagens Release versionadas.
- Separar o tráfego público do tráfego interno e conferir os cookies de sessão pelo Chromium.
- Publicar uma versão nova, voltar à anterior e verificar quais estados permanecem.
- Gerar um dump lógico e restaurá-lo em outro projeto Compose, com um PostgreSQL vazio.
- Conferir o login e distinguir os registros anteriores e posteriores ao backup.

## Conseguimos voltar a atender com os dados certos?

No [capítulo 25](25%20-%20Acompanhe%20a%20proposta%20com%20OpenTelemetry.md), seguimos a proposta do envio à publicação no catálogo. Imagine que Lia publica uma versão nova do MyMeetings e os usuários começam a relatar um problema no catálogo. Ela pode voltar à imagem anterior e continuar usando os dados do mesmo PostgreSQL. Se perder o banco, a operação muda. Será preciso reconstruir um banco a partir de um backup e descobrir até quando aquele backup representa o que aconteceu.

Nos dois casos, conseguir abrir a página inicial é só a primeira verificação. Também queremos saber se alguém consegue entrar, se o catálogo mostra o grupo esperado e qual versão está respondendo.

![Diagrama C4 do MyMeetings com o navegador, o frontend, a API, o PostgreSQL e o Mailpit.](imagens/c4-containers-atual.png)

*Figura 1. Topologia de referência desta edição, adaptada do C4 original de Kamil Grzybek. No staging, o Caddy entra entre o navegador e o frontend.*

## 1. Termine o HTTPS no Caddy

O arquivo `compose.staging.yaml` define um ambiente próprio. O Caddy escuta na porta 8443 do container. O Compose publica essa porta somente no loopback, na porta 5444 por padrão. O Caddy atende `mymeetings.localhost` com `tls internal`, que usa a CA local do Caddy. As chaves dessa CA e seus certificados ficam no volume `caddy-data`. [HTTPS local no Caddy](https://caddyserver.com/docs/automatic-https#local-https)

O proxy envia a página e as chamadas das funções de servidor ao TanStack Start. O servidor web chama a API pela rede privada `application`. A API, o migrador, o Mailpit e o PostgreSQL também participam da rede `data` conforme precisam. A verificação `/health/ready` é a única rota que o Caddy encaminha diretamente à API. O Mailpit usa uma segunda porta de loopback, 8060 por padrão. [Reverse proxy no Caddy](https://caddyserver.com/docs/caddyfile/directives/reverse_proxy)

```text
Navegador ── HTTPS ──> Caddy ──> servidor web ──> API ──> PostgreSQL
                          └── /health/ready ────> API
```

A conexão entre os containers usa HTTP em redes internas. A configuração `Network:HttpsTerminatedAtGateway` faz a API reconhecer o esquema HTTPS neste ambiente controlado. Ela se aplica quando a API só recebe conexões das redes internas do staging, atrás do gateway. Com `Identity:AllowLocalHttp=false`, a API emite os cookies com `Secure`. O servidor web repassa os cookies ao navegador, de modo que o login e o antiforgery continuam usando o mesmo domínio público. [ASP.NET Core atrás de proxies](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0) · [Política Secure dos cookies](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.http.cookiesecurepolicy?view=aspnetcore-10.0)

O smoke test copia para a pasta de estado apenas o certificado público da CA. O `./m curl --cacert` valida essa cadeia, e `--resolve` aponta o nome para o loopback preservando o hostname do HTTPS. A verificação exige readiness da API, HTML renderizado da página de login e o header HSTS. O ensaio com Chromium importa essa mesma CA em um perfil temporário e confere `Secure` no cookie antiforgery e `Secure` e `HttpOnly` no cookie de sessão.

## 2. Publique imagens versionadas e preserve os dados no rollback

Construímos três imagens para cada tag, uma da API, uma do servidor web e uma do migrador DbUp. `build` guarda a tag no rótulo OCI `org.opencontainers.image.version` e rejeita reutilizar uma tag local. Neste laboratório, as duas versões têm o mesmo comportamento e IDs de imagem distintos. O rótulo permite verificar exatamente qual conjunto está em execução sem misturar a troca de imagem com uma mudança de produto.

`deploy v2` verifica as imagens, garante que o PostgreSQL está saudável, aplica as migrations e troca os containers da API e do frontend. Em seguida, roda o smoke HTTPS. Se o migrador falhar, o script interrompe o deploy antes de trocar os containers. O smoke test informa se a nova versão responde bem após a troca. A decisão de voltar à tag anterior fica com quem opera o ambiente. [Deploy e atualização com Docker Compose](https://docs.docker.com/compose/how-tos/production/)

`rollback v1` volta a selecionar as imagens da API e do frontend de `v1`. O mesmo banco, o volume de chaves do ASP.NET Core e a CA do Caddy permanecem em uso. Por isso, no laboratório, a sessão existente continua válida. O rollback depende de a versão anterior conseguir operar com o schema já aplicado. Quando uma mudança de schema não é compatível com as duas versões, planeje a evolução em etapas antes de usar essa estratégia.

| Estado | Ao passar de v1 para v2 e voltar para v1 |
| --- | --- |
| API e frontend | Os containers passam a usar as imagens da tag solicitada. |
| PostgreSQL | Preserva dados e migrations aplicadas. |
| Chaves do ASP.NET Core | Ficam no volume `identity-keys` e mantêm a capacidade de ler cookies em circulação. |
| CA do Caddy | Fica no volume `caddy-data` e preserva a confiança no domínio local. |

## 3. Restaure o recorte que o dump representa

O script chama `pg_dump --format=custom` com a ferramenta que já vem na imagem do PostgreSQL 18. Escreve o arquivo num temporário com permissões restritas e só disponibiliza o nome final depois que a exportação termina com sucesso. O dump inclui os dados, o schema e a tabela de histórico do DbUp desse banco. [Documentação do pg_dump](https://www.postgresql.org/docs/18/app-pgdump.html)

Para restaurar, suba outro projeto Compose. O nome do projeto dá ao PostgreSQL de destino seu próprio volume. O script verifica se o banco está vazio e inicia `pg_restore --single-transaction --exit-on-error`. Assim uma falha interrompe a operação e reverte o conjunto importado. As opções `--no-owner` e `--no-privileges` usam a conta criada no destino, que neste laboratório tem o mesmo papel de aplicação. O dump é de um banco e, neste roteiro, os objetos e dados necessários vêm dele. [Documentação do pg_restore](https://www.postgresql.org/docs/18/app-pgrestore.html)

A CA e as chaves de sessão são volumes separados. Escolhemos gerar volumes novos na restauração. O cookie do ambiente de origem deixa de dar acesso, mas a conta com seu hash de senha está no banco restaurado. Assim o usuário consegue entrar novamente. O migrador lê o histórico recuperado do dump ao executar o deploy seguinte.

### Uma tabela pode se esconder no esquema padrão

Imagine um destino sem esquemas de negócio. Há somente uma tabela em `public`, com uma linha de valor 17. A restauração pode até terminar, mas o resultado já mistura dois acervos. Por isso a bancada exige também que não haja relações em `public`. O roteiro cria uma sentinela na base descartável, exige a recusa e confere o 17 com o esquema `meetings` ainda ausente. Só então descarta a própria sentinela, restaura a cópia e testa a recusa de uma segunda restauração.

Fora da bancada, preserve qualquer objeto que encontrar e escolha um destino novo. A verificação cobre os esquemas e relações usados no exercício. Ela não identifica todos os tipos de objeto do PostgreSQL nem impede outra sessão de gravar depois da consulta.

## Exercício 1 · Rode deploy, rollback e restauração no Docker

Na pasta `mymeetings-livro` do capítulo 25, baixe o [anexo incremental do capítulo 26](arquivos/mymeetings-capitulo-26-staging-https.tar.gz) ao lado de `MyMeetings.slnx`.

```bash
./m tar -tzf mymeetings-capitulo-26-staging-https.tar.gz
./m tar -xzf mymeetings-capitulo-26-staging-https.tar.gz
bash scripts/test-staging.sh
```

O ensaio usa Bash e Docker com Compose. Ele cria dois projetos descartáveis, constrói `v1` e `v2` e valida o login, a proposta e a aprovação no Chromium pelo domínio HTTPS. Depois de gerar o dump, grava uma segunda proposta no banco de origem. Confere os IDs das imagens durante o deploy e o rollback e verifica que a sessão original continua válida. No banco de destino, confere o novo login e o catálogo restaurado. O ensaio recusa um segundo restore em um banco já preenchido e remove seus próprios containers e volumes ao terminar.

No roteiro automático, `choose_project` prepara a configuração do banco antes de qualquer criação de container. A inicialização e o migrador leem a mesma configuração. A comparação dos identificadores e estados das propostas complementa os cartões verificados pelo Chromium.

## Exercício 2 · Faça manualmente a troca de versão

Abra um terminal novo na raiz de `mymeetings-livro`. A pasta `.local/staging` guarda a senha de PostgreSQL gerada para o ambiente, o certificado público da CA e os arquivos do smoke test. As ações de linha de comando mantêm o estágio ativo enquanto você o inspeciona.

```bash
bash scripts/staging.sh build v1
bash scripts/staging.sh deploy v1

./m curl --noproxy '*' --cacert .local/staging/root.crt \
  --resolve mymeetings.localhost:5444:127.0.0.1 \
  --fail --silent --show-error https://mymeetings.localhost:5444/health/ready
```

Para explorar de forma interativa, confie na CA do staging em um perfil de navegador de laboratório e abra [MyMeetings no staging](https://mymeetings.localhost:5444/entrar). A caixa do [Mailpit local](http://127.0.0.1:8060/) recebe os códigos de confirmação. Use o primeiro deploy para criar uma conta e uma proposta. Antes de mudar de versão, anote o estado que aparece em **Minhas propostas**. Guarde essa proposta como P.

```bash
bash scripts/staging.sh build v2
bash scripts/staging.sh deploy v2
```

Confira se sua sessão ainda mostra P. Volte à versão anterior.

```bash
bash scripts/staging.sh rollback v1
```

Verifique se P continua disponível depois de voltar a `v1`.

## Exercício 3 · Restaure o banco em outro projeto

Com o staging de origem rodando, faça o dump. Use um caminho novo se já houver uma cópia com esse nome. Repita o mesmo caminho no comando de restauração. A restauração usa um projeto diferente e pode rodar ao lado do original.

```bash
bash scripts/staging.sh backup .local/staging/mymeetings.dump
```

Após o backup, envie outra proposta Q na origem com nome diferente. Confirme que P e Q aparecem antes de iniciar o destino. Escolha um projeto novo e uma pasta de estado própria para o destino. O comando de restauração exige um banco vazio.

```bash
(
  set -e
  export COMPOSE_PROJECT_NAME=mymeetings-livro-staging-restore
  export MYMEETINGS_STAGING_STATE_DIR=.local/staging/restore
  export MYMEETINGS_STAGING_HTTPS_PORT=5445
  export MYMEETINGS_STAGING_MAIL_PORT=8061

  bash scripts/staging.sh restore .local/staging/mymeetings.dump
  bash scripts/staging.sh deploy v1
)
```

Abra [o staging restaurado](https://mymeetings.localhost:5445/entrar) com a CA pública de `.local/staging/restore/root.crt` em um perfil separado do navegador. Entre com a conta criada antes do dump e compare **Minhas propostas** com o ambiente original. A proposta que existia na hora da exportação deve aparecer nos dois. A que veio depois deve aparecer somente na origem. Ao terminar, encerre primeiro o destino dentro dos parênteses. O último comando encerra a origem. Os dois conjuntos de volumes ficam preservados.

```bash
(
  export COMPOSE_PROJECT_NAME=mymeetings-livro-staging-restore
  export MYMEETINGS_STAGING_STATE_DIR=.local/staging/restore
  export MYMEETINGS_STAGING_HTTPS_PORT=5445
  export MYMEETINGS_STAGING_MAIL_PORT=8061
  bash scripts/staging.sh down
)
bash scripts/staging.sh down
```

## Qual volta preserva as duas propostas?

Chame o pedido de Lia de P e o de Rui de Q. Faça uma linha do tempo na ordem P, cópia do banco, Q, versão com defeito. O banco continua íntegro. Há duas ações possíveis. Trocar as imagens em execução ou criar outro banco a partir da cópia. Antes de escolher, diga quais IDs você espera encontrar depois de cada ação.

**Resposta comentada.** Se a versão anterior entende o esquema e os dados atuais, troque as imagens e conserve o banco. Consulte P e Q. A página voltar a abrir sem Q ainda seria uma recuperação incompleta. Se a versão anterior exige uma coluna removida, trocar apenas as imagens pode prolongar a falha. Confira a compatibilidade antes de decidir.

A restauração em um volume vazio deve trazer P e deixar Q de fora. Essa ausência verifica o instante da cópia. Para aceitar esse caminho em um incidente real, a equipe precisa saber se pode perder o intervalo desde a cópia e como recuperar ou reconciliar as gravações posteriores. No exercício, preserve o banco de origem para comparar. Não use a restauração como teste sobre o único exemplar dos dados.

## Revisão final · Leve estas decisões para outro projeto

No MyMeetings, Meetings registra a proposta e Administration decide sua aprovação. O [capítulo 8, sobre outbox e inbox](08%20-%20Leve%20a%20proposta%20de%20Meetings%20at%C3%A9%20Administration.md), mostrou como cada módulo confirma a própria gravação. No [capítulo 9](09%20-%20Autorize%20e%20aplique%20a%20aprova%C3%A7%C3%A3o.md), a autorização e a transação impediram duas decisões para a mesma proposta. Os [testes do capítulo 22](22%20-%20Teste%20as%20fronteiras%20com%20PostgreSQL%20em%20Release.md) verificam referências entre módulos e efeitos reais no banco. Quando uma proposta atrasa, o [capítulo 25](25%20-%20Acompanhe%20a%20proposta%20com%20OpenTelemetry.md) permite distinguir espera por moderação de espera por entrega.

Escolha um fluxo de outro aplicativo, como confirmar um pedido ou devolver um livro. Identifique quem decide, quais dados precisam mudar juntos, qual mensagem pode ser repetida e como você observaria o resultado. Para a operação, acrescente duas perguntas. Qual versão da aplicação ainda funciona com o schema atual? Quais ações você espera recuperar com o backup mais recente?

`./m rehearsal` ensaia os dois ambientes descartáveis. Para a sua instalação local, `./m staging smoke` verifica a versão implantada. Insira no `case` de `m`, antes de `*)`.

```bash
# Encontros · comando
  rehearsal) bash scripts/test-staging.sh ;;
  staging) bash scripts/staging.sh "$@" ;;
```
