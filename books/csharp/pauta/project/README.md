# Pauta · APIs REST com ASP.NET Core

Este é o projeto final dos [16 capítulos em português](../pt-br/Sum%C3%A1rio.md). Para aprender construindo, siga o [capítulo 1](../pt-br/01%20-%20Um%20chamado%20chega%20%C3%A0%20equipe.md) em uma pasta vazia. Para reproduzir o incidente antes da correção, recupere a etapa 11 abaixo. Os dados são fictícios e os ambientes são locais.

## Execute a referência

Abra `project/` em um editor. Use um terminal compatível com Bash e Docker com Compose v2 ou posterior para containers Linux. A montagem inicial baixa imagens, ferramentas e pacotes. O SDK 10.0.405, ASP.NET Core 10.0.16, curl, jq, OpenSSL e Python ficam nos containers. O exercício final usa Npgsql 10.0.4 e PostgreSQL 18.7. Nenhuma dessas ferramentas precisa estar instalada na máquina.

Em Linux, se necessário, defina `DEV_UID` e `DEV_GID` em `.env` com os números de `id -u` e `id -g`. Para outra cópia da bancada, escolha também um `COMPOSE_PROJECT_NAME` e uma `PAUTA_HTTP_PORT` livres. A porta externa padrão é 5094 e a interna permanece 5094. Use finais de linha LF. Se perder a permissão de execução do atalho, use `chmod +x m` ou `sh m help`.

```bash
# Máquina
docker compose up -d --build --wait
docker compose exec dev dotnet build src/Pauta.Api -warnaserror
docker compose exec dev bash scripts/contrato.sh
docker compose exec dev dotnet run --project src/Pauta.Api --no-launch-profile -- --urls http://0.0.0.0:5094
```

O terceiro comando inicia processos temporários em portas livres e espera `OK — minimal` e `OK — mvc`. O quarto mantém a API de estudo no primeiro terminal. Em outro terminal, na mesma pasta, abra o Bash.

```bash
# Máquina
docker compose exec dev bash
```

```bash
# dev B
base=http://127.0.0.1:5094
curl -i "$base/chamados/42"
curl -i -X PUT "$base/chamados/42" --json '{"title":"Erro ao imprimir","priority":"normal"}'
python3 scripts/cliente.py "$base"
curl -fsS "$base/openapi/v1.json" | jq '.paths | keys'
```

O GET traz `200` com `ETag`. O PUT sem `If-Match` recebe `428`. O consumidor antigo ainda lê o item. O documento mostra três caminhos. Use Ctrl+C em A e `exit` em B. `docker compose down` encerra a bancada. Reiniciar a API em memória repõe o chamado inicial.

## Use o script quando souber o que quer executar

| Na máquina | Efeito |
| --- | --- |
| `./m help` | Lista as ações disponíveis |
| `./m up` e `./m down` | Prepara o container de estudo e depois o encerra |
| `./m shell` | Abre o Bash de `dev` |
| `./m build -warnaserror` | Compila o projeto com as opções fornecidas |
| `./m run` ou `./m mvc` | Seleciona uma única variante por vez na porta interna 5094 |
| `./m watch` | Observa alterações de código na versão minimal |
| `./m dotnet new web --help` | Encaminha os argumentos ao SDK, como `docker compose exec dev dotnet new web --help` |
| `./m test` | Exercita as duas variantes em memória no container `dev` |
| `./m test integration` | Executa a prova independente, com duas APIs e banco descartável |

Dentro do Bash de `dev` use `dotnet` diretamente. O script `m` pertence à máquina, onde está o Docker. O container de desenvolvimento não precisa controlar o Docker.

## Dispute a mesma edição no PostgreSQL

Use os comandos no mesmo terminal e reserve um projeto descartável para esta rodada. A senha é criada por um container temporário e fica no ambiente desta sessão até o `unset`. Não imprima a configuração resolvida. O comando `down --volumes` apaga o volume desse ensaio. Não use esse procedimento em uma base com dados a conservar.

```bash
# Máquina
PAUTA_PG_PASSWORD=$(docker run --rm --entrypoint cat postgres:18.7-alpine /proc/sys/kernel/random/uuid)
export PAUTA_PG_PASSWORD
docker compose -p "pauta-ensaio-$$" -f compose.pg.yaml up --build --abort-on-container-exit --exit-code-from testes
echo $?
docker compose -p "pauta-ensaio-$$" -f compose.pg.yaml down --volumes --rmi local
unset PAUTA_PG_PASSWORD
```

O atalho `./m test integration` faz a mesma operação e registra a limpeza na saída. Não requer `./m up`. O teste deve sair com zero, recuperar o mesmo chamado nas aberturas concorrentes, receber um `204` e um `412` nas edições e ler o conteúdo vencedor nas duas instâncias. Para inspecionar a tabela e reiniciar as APIs antes de apagar o volume, siga o [exercício do capítulo 16](../pt-br/16%20-%20Duas%20inst%C3%A2ncias%20e%20uma%20base%20comum.md).

O serviço de desenvolvimento usa memória na ausência de uma conexão. A suíte rápida zera essa configuração. O outro Compose usa a rede interna, o ambiente `Production` e credenciais descartáveis de laboratório. O SQL de inicialização só roda em uma base vazia. Nenhuma porta do banco ou das duas réplicas é publicada. Leitura, criação e edição são abertas na bancada. O encerramento exige um supervisor. As identidades de exercício são emitidas apenas em Development por uma requisição de loopback. Não exponha a bancada como serviço público.

## Reproduza uma etapa sem alterar a referência

Mantenha a pasta `../pt-br` ao lado deste projeto. Escolha uma etapa de `01` a `16` e um diretório que ainda não exista. A etapa 11 termina imediatamente antes do experimento com versões. Os exercícios temporários que introduzem erros ficam no texto.

```bash
# Máquina, em project/
docker compose run --build --rm -T --no-deps -v ../pt-br:/pt-br:ro dev python3 scripts/etapas.py 11 /work/etapas/11
cd etapas/11
printf 'COMPOSE_PROJECT_NAME=pauta11\nPAUTA_HTTP_PORT=5095\nDEV_UID=%s\nDEV_GID=%s\n' \
    "${DEV_UID:-$(id -u)}" "${DEV_GID:-$(id -g)}" > .env
./m up
./m build
./m test
./m down
```

Use essa pasta também no segundo terminal. Se houver um `COMPOSE_PROJECT_NAME` exportado no shell, ele prevalece sobre `.env`. Confira `docker compose ls` antes de escolher o nome. A pasta gerada contém os arquivos ensinados até aquela etapa. O teste `./m test` passa a existir no capítulo 10.

## Valide o livro a partir dos exemplos

Na pasta original `project/`, monte o código e o texto somente para leitura. O gerador confere os arquivos declarados e aplica as substituições em ordem. Rejeita âncoras ausentes ou repetidas, compara o resultado com a referência e reconstrói cada etapa em diretório temporário. Não interpreta os blocos de terminal como comandos. A validação executa os projetos e os scripts reconstruídos, por isso revise os fontes antes de rodar.

```bash
# Máquina
docker compose -p pauta-editorial -f compose.editorial.yaml run --build --rm -T livro
docker compose -p pauta-editorial -f compose.editorial.yaml down
./m test integration
```

| Etapa | Evidência que o teste procura |
| --- | --- |
| 01 | Duas escritas aceitas e a perda da urgência na leitura final |
| 02 | Identificador correlacionado com o log, rotas ausentes e métodos inválidos |
| 03 | Identidade dos serviços, escopo e descarte |
| 04 | Criação, endereço recebido, leitura e substituição |
| 05 | Corpo malformado, tipo de mídia, membro inesperado e erros por campo |
| 06 | Problema de aplicação e falha simulada sem detalhes da exceção |
| 07 | Encerramento recusado, permitido e observado no GET |
| 08 | Os mesmos cenários nas duas variantes |
| 09 | Filtro no POST, erro de JSON e experimento separado com a consulta inválida |
| 10 | Consumidor independente e suíte HTTP nos dois processos |
| 11 | Filtro por prioridade e progresso do cursor |
| 12 | Revalidação, precondições, mesclagem e disputa com conferência dos campos |
| 13 | Recibo original, endereço repetido e conflito de chave |
| 14 | Recusa durante a espera, prazo do cliente e liberação de vaga |
| 15 | Caminhos, cabeçalhos, respostas, esquema de acesso e cliente anterior |
| 16 | As mesmas verificações em memória e, na rodada separada, disputa entre réplicas com PostgreSQL |

As etapas 01 a 03 usam `scripts/primeiras-etapas.sh`, 04 a 09 usam `scripts/recursos.sh` e 10 a 16 usam a versão de `scripts/contrato.sh` de cada capítulo. `scripts/dupla.sh` testa o banco compartilhado. A prova de duas escritas não garante que o escalonador sempre as sobreponha. A justificativa da segurança da atualização está no predicado SQL do capítulo final.

## O que pode passar despercebido

A aula 5 recusa NUL com `422`. Na prova, o POST recusado não pode deixar um novo ID acessível, e o PUT com etiqueta válida deve preservar corpo e versão. A chave de abertura protege título e prioridade de forma independente. As instâncias em Production não emitem identidades. Depois de validar o recibo, o cliente de testes compila um processo de Development acessível só no próprio container. Ele usa exclusivamente o banco descartável, encerra duas vezes o chamado novo e permite conferir a versão nos dois servidores. Retire a condição de encerramento descrita na aula 16 em uma cópia. Espere dois `204` e falha na segunda leitura da etiqueta. Restaure antes de repetir.

## Evidências locais de 17 de dezembro de 2026

- Linux, Docker Engine 29.10.2 e Compose 5.8.1. As 16 etapas foram reconstruídas e testadas com SDK 10.0.405. Os 31 arquivos do percurso coincidiram com a referência. O experimento isolado de filtros também foi executado no SDK 11.0.101.
- A etapa 11 recuperada em uma pasta nova reproduziu o estado anterior à edição condicional. Na etapa 16 recuperada e no projeto de referência, as criações com a mesma chave devolveram o mesmo ID. Duas alterações da mesma versão tiveram um único sucesso. O conteúdo vencedor foi lido pelas duas APIs e persistiu após o reinício dos processos.
- Em cópias descartáveis, a suíte falhou ao trocar o nome de `errors`, aceitar uma versão antiga e remover o token da espera. Cada caso voltou a passar com a implementação do livro. Uma rodada adicional em Development com PostgreSQL confirmou os dois encerramentos autorizados no banco.
- Comandos completos e atalhos conservaram caminhos com espaços, saídas redirecionadas e o código de falha de um projeto inexistente. O monitor aplicou uma mudança no log durante a execução. Duas cópias disputaram a mesma porta. A segunda iniciou e voltou a funcionar depois de trocar a porta publicada e reiniciar a bancada.
- No leitor local com sessão, o sumário e os 16 capítulos abriram. A conferência comparou os 231 blocos renderizados com as fontes. O Chromium em largura de 360 px manteve as 15 tabelas e os blocos dentro da página, com rolagem interna quando necessária. A cópia real foi verificada nos capítulos 4, 8, 12 e 16.

A primeira montagem pode consultar os registros das imagens e de pacotes. O SDK emitiu um aviso de verificação de workloads opcionais no ambiente de ensaio. A restauração dos pacotes do projeto e as compilações passaram. Os ensaios não incluem identidade externa, infraestrutura pública, carga sustentada ou recuperação de desastre.

## O instante da medição

A etapa 9 confere a identificação das três tentativas nos dois formatos da API. O roteiro de contrato verifica que a edição proibida preserva o estado antes da intervenção do supervisor. No ensaio PostgreSQL da [aula 16](../pt-br/16%20-%20Duas%20inst%C3%A2ncias%20e%20uma%20base%20comum.md), procure `recibo original e edição preservada nos dois servidores`. Troque em uma cópia de `verify_saved` o arquivo `edited.json` por `a.json`. A conferência deve interromper o ensaio porque a abertura e a ficha atual pertencem a momentos diferentes. [Fonte do diagrama](diagramas/recibo.mmd).

### Revisão de 20/12/2026 · ASP.NET Core 10

O capítulo 8 compara as entradas e o 11 estabelece a cardinalidade dos filtros. Em `./m test`, os dois modos devem responder `400` para filtros vazios ou repetidos. A contraprova retira `Invalid("priority")` e procura um `200` indevido em MVC. As assinaturas dos capítulos 15 e 16 preservam a [consulta recebida](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.http.iquerycollection?view=aspnetcore-10.0) na borda. Essa política vale para os três parâmetros da página.
