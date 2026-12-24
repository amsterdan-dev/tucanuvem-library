# 3. A planta do Pátio

A lista de tarefas vai ganhar uma coluna na sexta. O catálogo continua recebendo peças. Se o seu único procedimento para publicar for derrubar todo o Compose, uma mudança pequena terá um custo previsível para quem nem usa a lista.

## Faça a divisão pelo que muda junto

Uma **imagem** contém os arquivos e instruções para iniciar um processo. Um **contêiner** é uma execução dessa imagem, com limites e uma camada gravável que desaparece quando ele é removido. O **volume** tem vida própria. A pasta de dados do PostgreSQL vai para um volume. O código da API vai para a imagem. Substituir a API não deve alterar nenhum registro.

Docker Compose descreve serviços, volumes e redes em YAML. Um *projeto* é um conjunto nomeado desses recursos. A escolha do nome afeta o que um comando vai atingir e até qual volume o banco encontrará na inicialização.

![O Caddy recebe os pedidos dos dois sites. Cada página consulta sua API e as duas APIs usam o servidor de banco com dados persistentes.](imagens/desenho-03.png)

O desenho é do servidor. `compose.yaml` dá o nome `patio-base` ao conjunto `porta` e `db`. O arquivo `apps/compose.yaml` será lido duas vezes, com `-p patio-tarefas` e `-p patio-catalogo`. Cada aplicação contém os serviços `web` e `api`. Os nomes longos do desenho são apelidos na rede. A base cria as redes. Para cada aplicação elas são `external`, já existem e pertencem a outro projeto. Essa palavra não significa que a internet consegue alcançá-las.

| Rede no servidor | Participantes | Portas de destino internas |
| --- | --- | --- |
| `patio-web-tarefas` | porta em 10.226.10.2, web e API de Tarefas | TCP 3000 e 8080 |
| `patio-web-catalogo` | porta em 10.226.20.2, web e API de Catálogo | TCP 3000 e 8080 |
| `patio-sql-tarefas` | API de Tarefas e db | TCP 5432 |
| `patio-sql-catalogo` | API de Catálogo e db | TCP 5432 |

O DNS interno do Docker resolve os nomes na rede de quem pergunta. Um nome curto compartilhado, como `api`, é ambíguo para o Caddy presente nas duas frentes. Os apelidos distintos evitam essa dúvida. O Node não ingressa na rede SQL. `internal: true` limita a conectividade externa dessa rede, mas a API também possui outra interface. Quem tomar o controle da API ainda terá os direitos do seu usuário SQL.

Só `porta` publica portas do Compose no host, TCP 80 e 443 e UDP 443. SSH em 22 pertence ao Ubuntu. O socket `/var/run/docker.sock` recebe ordens do daemon, o serviço administrativo do Docker. Quem consegue criar um contêiner com o disco do host montado pode modificar esse disco. Por isso não o montamos nos apps e não adicionamos a conta de entrega ao grupo `docker`.

### Se o Ubuntu já roda programas, por que trazer Docker?

Tente desenhar a atualização de um único site. Com o executável instalado em `/opt`, um usuário sem privilégios e uma unidade systemd, o Ubuntu pode iniciar a aplicação no boot, reiniciá-la e guardar registros. Para um binário pequeno é uma opção excelente. Agora Tarefas pede outra versão do Node e o Catálogo precisa continuar como está. Quem instala os dois ambientes, garante que o serviço iniciou com a versão correta e recupera a anterior no plantão?

No Pátio uma imagem reúne programa e dependências de execução. O Compose registra que imagem sobe, com quais limites, em quais redes e com quais dados externos. Ainda dependemos do kernel do host. Atualizar o Ubuntu, controlar o acesso ao motor e restaurar volumes continuam sendo tarefas nossas. Um painel que instala um segundo proxy e assume o ciclo de atualização criaria dois donos da mesma porta. Já uma plataforma gerenciada pode absorver esse trabalho em troca de preço, limites e menor controle.

Para escolher, responda onde está a única cópia da jarra. Apagar um processo e iniciá-lo com a mesma imagem recupera o programa. Um arquivo criado só na camada gravável do contêiner se perde ao **recriar** o contêiner. Um volume nomeado sobrevive à troca. Ele continua no disco que pode falhar. Essa diferença motiva a cópia externa do capítulo 7.

O motor tradicional deste livro tem privilégios no host. [Rootless](https://docs.docker.com/engine/security/rootless/) executa o motor e os contêineres em um espaço de usuários sem root. Merece avaliação quando é preciso reduzir esse risco. Muda, entre outros pontos, o acesso às portas baixas, os caminhos do estado e a supervisão. Os comandos de B pressupõem o motor do sistema. Executar a API como usuário sem privilégios dentro do contêiner resolve outra parte do problema.

## Bancada A, uma topologia para estudar sem publicar portas

Se você já montou ou extraiu `patio/`, abra essa pasta e comece no bloco de `docker version`. O primeiro bloco é só para quem ainda vai extrair o anexo do sumário. Os próximos capítulos partem desta execução contínua. O laboratório já aplica o primeiro SQL e inicializa os dois apps para que possamos examiná-los antes de operar o servidor em etapas. Anote o nome escolhido. Nos comandos da bancada, `${PATIO_LAB:?}` interrompe aquele comando se o nome estiver vazio. No servidor, use os mesmos nomes de imagem que você transferiu no capítulo 6.

```bash
# Linux pessoal, usuário comum, na pasta do download, destino patio ainda ausente
tar -tzf patio.tar.gz
tar -xzf patio.tar.gz
cd patio
```

```bash
# A
docker version
docker compose version
export PATIO_LAB=estudo
bash laboratorio/lab construir
bash laboratorio/lab iniciar
docker ps --filter "label=tucanuvem.patio=${PATIO_LAB:?}"
```

`construir` chama `docker build` para duas versões da API e uma da web. No capítulo 6 vamos repetir o comando individual. `iniciar` usa um banco descartável com `--network none` e conecta os demais processos ao mesmo espaço de rede via `--network container:patio-estudo-db`. Um espaço de rede agrupa interfaces e portas. Aqui todos compartilham o mesmo endereço de retorno e precisam de portas diferentes. O isolamento da bancada em relação ao exterior é real. A separação entre as quatro redes do desenho ainda precisa ser testada em uma VM.

| Serviço | Tarefas | Catálogo |
| --- | --- | --- |
| Entrada HTTP local | 18081 | 18082 |
| Node | 3001 | 3002 |
| ASP.NET Core | 8081 | 8082 |
| PostgreSQL | 5432 | 5432 |

Esse `127.0.0.1` pertence à bancada. Abra `m` no editor. A linha do caso `lab` entrega os argumentos a `bash laboratorio/lab`. Assim `./m lab iniciar` é a forma curta do passo que acabou de fazer. Não o repita. As duas formas abaixo são leituras e podem ser repetidas.

```bash
# A
bash laboratorio/lab testar
./m lab testar
```

Para construir o atalho, insira antes de `*)` em `caderno/m` a linha `lab) exec bash laboratorio/lab "$@" ;;`. Acrescente `lab construir|iniciar|testar|parar` à ajuda. `"$@"` preserva cada argumento, inclusive espaços. `exec` entrega o processo, sinais e código de retorno ao comando real. Para a infraestrutura, depois do primeiro `docker compose ps` do servidor inclua `base) exec docker compose "$@" ;;` e anuncie `base`. Execute a versão de estudo só na máquina do laboratório. Em R use a referência de origem conferida.

Espere seis serviços persistindo **durante o exercício**, uma prova de SSR e anexo e recusas de acesso indevido. Se o nome já estiver ocupado, não apague os recursos de outra sessão. Escolha um novo `PATIO_LAB` alfanumérico minúsculo, até 14 caracteres, e ajuste também os nomes literais dos exemplos. Se precisar interromper definitivamente, `bash laboratorio/lab parar` ou `./m lab parar` remove os contêineres e o banco descartável. Os arquivos de `.estado` permanecem privados. Para retomar do zero em um capítulo, consulte `scripts/etapa` no guia.

### Descubra a porta extra antes de abrir o servidor

Uma colega quer acessar o banco pelo notebook. Ela acrescenta uma linha, `5432:5432`. O primeiro número reserva uma porta no host. O segundo é o destino no contêiner. Sem endereço explícito a publicação normalmente atende nas interfaces do host. Um cliente na mesma rede Docker já chegava ao banco pelo nome do serviço. Expor a porta para resolver um problema do notebook mudou a superfície de ataque de toda a máquina.

Em A, use só dados de exemplo. [`config`](https://docs.docker.com/reference/cli/docker/compose/config/) resolve variáveis e combina arquivos para mostrar o modelo efetivo. O canal `|` entrega esse JSON ao verificador sem gravar o modelo em disco. Execute com `pipefail` para uma falha à esquerda aparecer no resultado.

```bash
# A, na raiz do download extraído
set -o pipefail
docker compose --env-file .env.example -f compose.yaml config --format json |
  docker run --rm -i --network none -v "$PWD/laboratorio/portas.mjs:/portas.mjs:ro" \
    node:26.14.0-alpine node /portas.mjs base
bash laboratorio/portas
```

O primeiro passo aceita apenas a entrada 80 e 443 TCP e 443 UDP em `porta`, sem publicação em `db`. O segundo lê também os dois projetos de aplicação e a extensão de observação. Ela admite os painéis apenas no endereço local, por onde entrará um túnel. O último modelo acrescenta **em memória** a publicação de PostgreSQL. Sem iniciar serviço algum, o verificador deve apontar `db` e sair com 4. O roteiro exige essa recusa, por isso termina com sucesso. Remover a asserção para obter tudo verde eliminaria o teste mais importante.

Abra `m`. O ramo compartilhado passa o nome da ação para `bash "laboratorio/$acao"`. Para construir a primeira parte, acrescente `portas) exec bash laboratorio/portas "$@" ;;` ao `case` de `caderno/m` e `portas` à ajuda. A partir de agora use `./m portas` para repetir os quatro modelos e a contraprova. Compare um a um os campos de `laboratorio/portas.mjs` antes de aceitar uma nova porta. Uma mudança legítima de política exige rever também o teste.

A prova vale para esses arquivos e variáveis de exemplo. Uma variável exportada no terminal pode prevalecer sobre o arquivo, e um contêiner antigo pode continuar ativo. Compare na máquina, em R, `docker ps --format 'table {{.Names}}\t{{.Ports}}'`, as interfaces e as tentativas de fora. `5432/tcp` sozinho e `0.0.0.0:5432->5432/tcp` são resultados muito diferentes. Consulte a [publicação de portas](https://docs.docker.com/engine/network/port-publishing/). Não poste o modelo real em um chamado. Ele pode revelar variáveis sensíveis.

## Servidor B, instale o motor uma vez

Use uma instalação limpa sem pacotes conflitantes. Se `docker.io`, `containerd` ou uma instalação anterior já atenderem outro sistema, não os remova para seguir o livro. Separe uma VM. No Ubuntu 24.04, use o repositório oficial e uma chave restrita a essa origem.

```bash
# B
sudo apt update
sudo apt install ca-certificates curl ufw
sudo install -m 0755 -d /etc/apt/keyrings
sudo curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
sudo chmod a+r /etc/apt/keyrings/docker.asc
sudo tee /etc/apt/sources.list.d/docker.sources >/dev/null <<EOF
Types: deb
URIs: https://download.docker.com/linux/ubuntu
Suites: noble
Components: stable
Architectures: $(dpkg --print-architecture)
Signed-By: /etc/apt/keyrings/docker.asc
EOF
sudo apt update
sudo apt install docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
sudo systemctl enable --now docker
sudo docker version
sudo docker compose version
ip route
sudo docker network ls
```

`noble` é o codinome da distribuição escolhida. `Signed-By` informa qual chave pode autenticar o índice. `enable --now` inicia o serviço e programa sua partida no boot. Registre as versões disponíveis hoje. A instalação pelo canal estável pode diferir da bancada. Confira se as faixas 10.226.10.0/24 e 10.226.20.0/24 estão livres, inclusive em VPNs. Se coincidirem, escolha outro prefixo privado livre da forma `10.N` em `REDE`, com N entre 0 e 255, sem zeros à esquerda. No capítulo 6 você vai conferir os dois `PROXY` derivados desse valor.

Use o pacote original ou gere a sua cópia limpa pela [Montagem G](Montagem%20G%20-%20O%20mapa%20e%20a%20folha%20de%20plant%C3%A3o.md), na seção “Uma distribuição para o servidor do capítulo 3”. Revise a lista, transfira por SSH e verifique a soma na origem e no destino. Copiar a pasta de trabalho inteira depois da bancada levaria segredos locais.

```bash
# A, com a distribuição limpa ao lado da pasta patio e IP definido
sha256sum ../patio.tar.gz
scp -i ~/.ssh/patio_admin ../patio.tar.gz operador@"$IP":
```

```bash
# B, instalação nova, confira a soma e a lista antes de extrair
sha256sum patio.tar.gz
tar -tzf patio.tar.gz
```

Pare se as somas diferirem, se houver caminhos absolutos, componentes `..` ou arquivos fora de `patio/`. A soma compara os dois arquivos. A confiança na origem do download continua necessária. Em B, confirme também que `/srv/patio` ainda não existe antes de extrair como administrador.

```bash
# B
sudo install -d -m 700 /srv/patio
sudo tar -xzf patio.tar.gz --no-same-owner --strip-components=1 -C /srv/patio
sudo -i
```

Ao abrir uma sessão de login, o sudo inicia outro shell. No novo prompt confirme o usuário e a pasta antes de criar a configuração.

```bash
# R
id -un
cd /srv/patio
pwd
```

Removemos o primeiro componente `patio/` dos caminhos. Agora `/srv/patio` é a raiz. Confira `root` e `/srv/patio`. Em R use um editor já instalado, como o nano. Para a VM fechada, na próxima edição do arquivo use `TAREFAS=http://tarefas.test` e `CATALOGO=http://catalogo.test`. Para os nomes públicos use os domínios sem protocolo. Salve a alteração antes de executar `preparar`. Os arquivos executados com privilégios devem pertencer a root e estar protegidos de escrita pela conta de entrega.

```bash
# R, uma vez na instalação nova
umask 077
cp .env.example .env
nano .env
```

Use uma senha nova, exclusiva do acesso à oficina e com pelo menos 16 caracteres. O script seguinte vai pedi-la no terminal sem mostrar a digitação. Se um comando falhar, pare no primeiro erro, sem avançar à criação do banco.

```bash
# R, em /srv/patio
bash scripts/preparar
docker compose config -q
docker compose up -d --wait db
docker compose ps
docker compose exec -T db pg_isready -h 127.0.0.1 -U postgres
```

Edite os dois nomes e o prefixo de imagens, sem protocolo no domínio público. Na VM privada deixe o proxy parado até escolher os nomes locais do capítulo 4. `.env` fornece parâmetros ao Compose. `.estado` guardará as imagens escolhidas por aplicação. `.segredos` recebe senhas aleatórias e um hash da senha web que você define no prompt oculto. O diretório 700 protege a travessia. Os arquivos montados individualmente precisam ser legíveis pelos usuários internos. Conserve o diretório restrito e monte só o segredo necessário. Esses arquivos continuam em texto no disco. Não publique a saída integral de `config` ou de `inspect`.

`config -q` resolve o modelo sem despejá-lo. `-d` deixa o serviço em segundo plano. `--wait` espera o teste de saúde. Na imagem 18 montamos `/var/lib/postgresql`, acima do diretório de dados versionado. O banco pode estar aceitando conexões e ainda faltar a tabela. Esse é o motivo para manter um segundo teste na API.

O limite de 1536 MiB restringe o banco. `restart: unless-stopped` ajuda quando o processo sai e respeita uma parada deliberada. Um processo vivo classificado `unhealthy` não ganha reinício automático só por essa marca. `depends_on` com `service_healthy` condiciona o início da web. Depois disso, ela precisa lidar com falhas da API.

## Fontes e versões

Consulta em 18/12/2026. Docker Engine 29.10.2, Compose v5.8.1 e PostgreSQL 18.7 no ensaio. [Instalação no Ubuntu](https://docs.docker.com/engine/install/ubuntu/), [redes](https://docs.docker.com/compose/how-tos/networking/), [ordem de partida](https://docs.docker.com/compose/how-tos/startup-order/), [segurança](https://docs.docker.com/engine/security/), [volumes](https://docs.docker.com/engine/storage/volumes/), [segredos](https://docs.docker.com/compose/how-tos/use-secrets/) e [serviços](https://docs.docker.com/reference/compose-file/services/). A topologia da VM foi verificada como configuração.

## Sua vez

No laboratório compare `docker inspect -f '{{.HostConfig.NetworkMode}}' "patio-${PATIO_LAB:?}-tarefas"` e `docker port "patio-${PATIO_LAB:?}-porta"`, em A. Na VM compare em R `docker compose ps` com `./m base ps` e confira o volume de `db` com `docker volume ls --filter label=com.docker.compose.project=patio-base`.

### Depois da tentativa

O contêiner local usa a rede de outro contêiner e nenhuma porta publicada. Na VM o banco deve estar saudável com volume identificado e sem mapeamento público de 5432. Se um banco existente parecer vazio após mudar o nome do projeto, interrompa gravações, compare os volumes e volte ao nome anterior antes de migrar. Evite `down -v`, que pode remover a própria persistência que você está procurando.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
