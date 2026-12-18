# 3. A planta do Pátio

A lista de tarefas vai ganhar uma coluna na sexta. O catálogo continua recebendo peças. Se o seu único procedimento para publicar for derrubar todo o Compose, uma mudança pequena terá um custo previsível para quem nem usa a lista.

## Faça a divisão pelo que muda junto

Uma **imagem** contém os arquivos e instruções para iniciar um processo. Um **contêiner** é uma execução dessa imagem, com limites e uma camada gravável que desaparece quando ele é removido. O **volume** tem vida própria. A pasta de dados do PostgreSQL vai para um volume. O código da API vai para a imagem. Substituir a API não deve alterar nenhum registro.

Docker Compose descreve serviços, volumes e redes em YAML. Um *projeto* é um conjunto nomeado desses recursos. A escolha do nome afeta o que um comando vai atingir e até qual volume o banco encontrará na inicialização.

```mermaid
flowchart TD
  X[Internet] --> P[porta]
  P --> WA[web-tarefas]
  P --> WB[web-catalogo]
  P --> AA[api-tarefas]
  P --> AB[api-catalogo]
  WA --> AA
  WB --> AB
  AA --> D[db]
  AB --> D
  D --> V[dados]
```

O desenho é do servidor. `compose.yaml` dá o nome `patio-base` ao conjunto `porta` e `db`. O arquivo `apps/compose.yaml` será lido duas vezes, com `-p patio-tarefas` e `-p patio-catalogo`. Cada aplicação contém os serviços `web` e `api`. Os nomes longos do desenho são apelidos na rede. A base cria as redes. Para cada aplicação elas são `external`, já existem e pertencem a outro projeto. Essa palavra não significa que a internet consegue alcançá-las.

| Rede no servidor | Participantes | Portas de destino internas |
| --- | --- | --- |
| `patio-web-tarefas` | porta em 10.226.10.2, web e API de Tarefas | TCP 3000 e 8080 |
| `patio-web-catalogo` | porta em 10.226.20.2, web e API de Catálogo | TCP 3000 e 8080 |
| `patio-sql-tarefas` | API de Tarefas e db | TCP 5432 |
| `patio-sql-catalogo` | API de Catálogo e db | TCP 5432 |

O DNS interno do Docker resolve os nomes na rede de quem pergunta. Um nome curto compartilhado, como `api`, é ambíguo para o Caddy presente nas duas frentes. Os apelidos distintos evitam essa dúvida. O Node não ingressa na rede SQL. `internal: true` limita a conectividade externa dessa rede, mas a API também possui outra interface. Quem tomar o controle da API ainda terá os direitos do seu usuário SQL.

Só `porta` publica portas do Compose no host, TCP 80 e 443 e UDP 443. SSH em 22 pertence ao Ubuntu. O socket `/var/run/docker.sock` recebe ordens do daemon, o serviço administrativo do Docker. Quem consegue criar um contêiner com o disco do host montado pode modificar esse disco. Por isso não o montamos nos apps e não adicionamos a conta de entrega ao grupo `docker`.

## Bancada A, uma topologia para estudar sem publicar portas

Se ainda não extraiu o anexo do sumário, use o gerenciador de arquivos ou o terminal. Os próximos capítulos partem desta execução contínua. O laboratório já aplica o primeiro SQL e inicializa os dois apps para que possamos examiná-los antes de operar o servidor em etapas.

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
docker ps --filter label=margem.patio=estudo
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

`noble` é o codinome da distribuição escolhida. `Signed-By` informa qual chave pode autenticar o índice. `enable --now` inicia o serviço e programa sua partida no boot. Registre as versões disponíveis hoje. A instalação pelo canal estável pode diferir da bancada. Confira se as faixas 10.226.10.0/24 e 10.226.20.0/24 estão livres, inclusive em VPNs. Se coincidirem, escolha outro prefixo privado livre em `REDE` e ajuste os dois `PROXY` do capítulo 6.

Transfira o **pacote original** por SSH e verifique a soma na origem e no destino. Se você fez alterações, gere uma distribuição limpa e revise a lista. Copiar a pasta de trabalho inteira depois da bancada levaria segredos locais.

```bash
# A, supondo o arquivo original ao lado da pasta extraída e IP definido
sha256sum ../patio.tar.gz
scp -i ~/.ssh/patio_admin ../patio.tar.gz operador@"$IP":
```

```bash
# B, instalação nova, confira a soma e a lista antes de extrair
sha256sum patio.tar.gz
tar -tzf patio.tar.gz
sudo install -d -m 700 /srv/patio
sudo tar -xzf patio.tar.gz --no-same-owner --strip-components=1 -C /srv/patio
sudo -i
cd /srv/patio
```

Removemos o primeiro componente `patio/` dos caminhos. Agora `/srv/patio` é a raiz. Em R use um editor já instalado, como o nano. Os arquivos executados com privilégios devem pertencer a root e estar protegidos de escrita pela conta de entrega.

```bash
# R, uma vez na instalação nova
umask 077
cp .env.example .env
nano .env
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

No laboratório compare `docker inspect -f '{{.HostConfig.NetworkMode}}' patio-estudo-tarefas` e `docker port patio-estudo-porta`, em A. Na VM compare em R `docker compose ps` com `./m base ps` e confira o volume de `db` com `docker volume ls --filter label=com.docker.compose.project=patio-base`.

### Depois da tentativa

O contêiner local usa a rede de outro contêiner e nenhuma porta publicada. Na VM o banco deve estar saudável com volume identificado e sem mapeamento público de 5432. Se um banco existente parecer vazio após mudar o nome do projeto, interrompa gravações, compare os volumes e volte ao nome anterior antes de migrar. Evite `down -v`, que pode remover a própria persistência que você está procurando.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
