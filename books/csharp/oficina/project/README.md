# Oficina · DDD aplicado com C#

Este é o projeto final dos [13 capítulos em português](../pt-br/Sum%C3%A1rio.md). Para construir junto com Rui e Bia, comece em uma pasta vazia ou extraia uma das etapas descritas abaixo. Os dados, a oficina e a garantia são fictícios.

Em Orçamentos, o cliente aceita uma versão da proposta. Em Execução, a equipe só pode liberar a ordem quando a garantia cobrir a mesma versão. A oficina precisa distinguir uma cópia de mensagem de uma autorização que chegou tarde. A demonstração reproduz os dois casos e mostra a ficha, o recibo e o painel.

## Primeira partida

Use um editor, Bash e Docker com Compose para containers Linux. A primeira instalação baixa imagens, pacotes do sistema e dependências NuGet. Na pasta `project/`, use `chmod +x m` se a cópia tiver perdido a permissão. Se o nome ou a porta já estiverem ocupados, escolha outros nos dois terminais. `./m up` cria o `.env` com os IDs do usuário e do grupo se o arquivo ainda não existir.

```bash
# Máquina A
export COMPOSE_PROJECT_NAME=oficina-estudo
export OFICINA_PORT=5560
./m help
./m up
./m dotnet --version
./m dotnet restore Oficina.slnx
./m build -warnaserror
./m test --no-build --minimum-expected-tests 65
./m revisoes
./m watch
```

Confira o SDK 10.0.405, 65 casos no conjunto e cinco na seleção da revisão. O último comando mantém o servidor com recarga de arquivos. Em outro terminal entre no serviço. A porta interna continua sendo 5560 mesmo com outra porta na máquina.

```bash
# Máquina B
export COMPOSE_PROJECT_NAME=oficina-estudo
export OFICINA_PORT=5560
docker compose exec dev bash
```

```bash
# dev
base=http://localhost:5560
curl -fsS "$base/pronto" | jq .
resposta=$(curl -fsS -H 'Content-Type: application/json' \
    -d '{"servico":"Correia","centavos":18000}' "$base/atendimentos")
id=$(echo "$resposta" | jq -er .id)
caminho="$base/atendimentos/$id"
curl -fsS -H 'Content-Type: application/json' \
    -d '{"versao":1}' "$caminho/aceites" | jq .
parecer=$(jq -nc --arg id "$id" '{referencia:$id,edicao:1,codigo:"AUT"}')
curl -fsS -H 'Content-Type: application/json' \
    -d "$parecer" "$caminho/pareceres" | jq .
curl -fsS "$caminho" | jq .
exit
```

Observe o aceite com cobertura pendente, depois a liberação da versão 1. Para experimentar reenvios, conserve o mesmo `id`. Criar um atendimento novamente cria outra identidade. Interrompa o acompanhamento com Ctrl+C no terminal A.

## Comando e atalho

O percurso no livro apresenta a forma integral de cada operação antes de construir o atalho. No projeto pronto, escolha uma das colunas.

| Comando na máquina | Atalho |
| --- | --- |
| `docker compose up -d --build --wait` depois de preparar o `.env` | `./m up` |
| `docker compose exec dev bash` | `./m shell` |
| `docker compose exec dev dotnet new classlib --dry-run -o "minha oficina"` | `./m dotnet new classlib --dry-run -o "minha oficina"` |
| `docker compose exec dev dotnet build tests/Checks -warnaserror` | `./m build -warnaserror` |
| `docker compose exec dev dotnet test --project tests/Checks` | `./m test` |
| `docker compose exec dev dotnet test --project tests/Checks --filter-class OrdemTests --minimum-expected-tests 1` | `./m only OrdemTests` |
| `docker compose exec dev dotnet test --project tests/Checks --filter-class RevisaoTests --output Detailed --minimum-expected-tests 5` | `./m revisoes` |
| `docker compose exec dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5560` | `./m watch` |
| `docker compose down` | `./m down` |

`./m dotnet` passa todos os argumentos para a CLI. Em `./m shell` use o próprio `dotnet`. Para investigar uma falha, reduza a seleção a uma classe e procure a primeira divergência na saída de `./m test --output Detailed`. Para consultar a árvore de dependências com os avisos do NuGet, use `./m dotnet list tests/Checks package --vulnerable --include-transitive`.

## Persistência e isolamento

`./m down` preserva o volume `perfil`, o cache e `/state/student/oficina.db`. Use o mesmo projeto Compose para voltar com `./m up` e `./m watch`. Para descartar **todos os dados fictícios e o cache** dessa bancada, confirme o projeto e execute `docker compose down --volumes`. A aplicação cria as tabelas ausentes. Um esquema anterior exige planejamento de migração.

Os testes de dados e os servidores de teste usam arquivos SQLite temporários por cenário. A imagem Release do ensaio usa um arquivo dentro do próprio container. Os testes não precisam do socket Docker. A aplicação de estudo publica somente no loopback da máquina.

## Recuperar uma etapa

Com `../pt-br` ao lado da pasta `project/` e a bancada configurada, extraia o ponto de partida do capítulo 10. A rotina recusa sobrescrever etapas existentes. O exemplo usa um subshell para manter o nome e a porta originais depois da experiência.

```bash
# Máquina
docker compose run --rm --no-deps -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 09
(
  set -eu
  cd etapas/09
  export COMPOSE_PROJECT_NAME=oficina-arquivo
  export OFICINA_PORT=5561
  ./m up
  ./m only ArquivoTests
  ./m down
)
```

Escolha um número de `01` a `13`. As pastas extraídas reproduzem o fim do capítulo indicado. Para preservar uma modificação, guarde uma cópia fora de `etapas/`, que o Git ignora.

## O que cada mudança põe em risco

| Capítulo | Total de testes | Alteração deliberada na cópia descartável |
| --- | ---: | --- |
| 01 | 4 | Aceitar uma única decisão |
| 02 | 11 | Considerar espaços nas pontas uma mudança de serviço |
| 03 | 16 | Forçar um aceite ao trocar de escopo |
| 04 | 22 | Gerar outro fato ao repetir a confirmação |
| 05 | 29 | Converter pendência ou negativa em autorização |
| 06 | 34 | Inventar cobertura ao avançar a versão |
| 07 | 40 | Esquecer o aceite ao retomar a proposta |
| 08 | 44 | Consumir uma gravação sem mudança |
| 09 | 52 | Omitir a execução do comando de inserção do recibo |
| 10 | 57 | Permitir gravar uma liberação com fato ausente ou trocado |
| 11 | 60 | Contar novamente um cartão já copiado |
| 12 | 63 | Responder 400 ao conflito de versão |
| 13 | 65 | Reintroduzir a propriedade ambígua no orçamento |

## Reconstrução editorial

Execute na pasta `project/`. A rotina lê os marcadores de arquivo e de substituição do Markdown, exige os caminhos previstos e trechos inequívocos e compara os 44 arquivos finais com a referência. Os blocos de terminal são instruções para o leitor e não são executados pelo extrator.

```bash
# Máquina
(
  set -eu
  export COMPOSE_PROJECT_NAME="oficina-editorial-$$"
  trap 'docker compose down --volumes --rmi local' EXIT
  docker compose run --rm --build --no-deps -T \
    -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh
)
```

Reserve alguns minutos. Cada etapa compila com avisos tratados como erros, precisa passar no número exato de exemplos e recebe o defeito da tabela. A rotina exige a saída 2, o teste esperado e um sinal específico da falha. Os arquivos da edição e da referência ficam montados para leitura.

## Ensaio em rede

O bloco escolhe um nome novo e remove apenas o ambiente desse ensaio ao sair.

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="oficina-ensaio-${id:?}"
  echo "Ensaio $project"
  trap 'docker compose -p "$project" -f compose.rede.yaml down --volumes --rmi local' EXIT
  docker compose -p "$project" -f compose.rede.yaml up --build --abort-on-container-exit --exit-code-from client
)
```

A alternativa `./m wire` usa um identificador aleatório por execução e solicita a limpeza ao sair. O cliente verifica a prontidão, cria um caso, troca a correia pelo tensor e tenta usar as duas decisões antigas. Espera conflito, envia as duas da versão 2 e repete a autorização. Depois testa a proibição de nova revisão e a atualização do painel duas vezes. Confira “Somente a versão 2 foi liberada, uma vez.” e saída zero.

## Conferir a gravação

O repositório aceita uma abertura sem decisões na versão 1. Ao salvar, a leitura deve corresponder à ficha persistida, inclusive se o controle estiver certo. Uma alteração válida revisa o escopo ou acrescenta uma confirmação. A liberação exige o recibo da mesma versão e encerra a ficha. Verifique o comportamento com `./m only ArquivoTests` e `./m only ConcorrenciaTests`.

Na API, uma mensagem com duas propriedades `edicao` recebe 400. A prova em `ApiTests` envia os bytes do JSON ambíguo e consulta as duas decisões antes de concluir a liberação da ordem.

## Limites

A garantia é simulada por mensagens HTTP. A API não autentica remetentes, não trata revogações, não deduplica a criação de atendimentos e não envia mensagens externas. O painel depende de atualização manual. As duas raízes compartilham uma transação local. O teste de concorrência força leituras da mesma fotografia, sem medir desempenho sob carga. O arquivo de recibos não contém todo o histórico da negociação.

## Provas de 17 de dezembro de 2026

Linux amd64, Docker 29.10.2, Compose 5.8.1, SDK 10.0.405, ASP.NET Core e Microsoft.Data.Sqlite 10.0.16, xUnit v3 4.0.4. A verificação usou ferramentas dos containers.

- Comparamos as 13 etapas extraídas do livro com as construções incrementais. Os 44 arquivos ensinados no projeto final coincidiram com a referência. As etapas compilaram e passaram com os totais da tabela. Os 13 defeitos foram identificados pelo teste e pela falha esperados.
- A extração da etapa 09 recusou uma segunda gravação no mesmo destino. A cópia extraída iniciou em outro projeto Compose. Os quatro exemplos de arquivo e os cinco de revisão passaram ali.
- Em uma cópia limpa, os 60 casos passaram antes e depois de recriar o serviço. A classe de revisão apresentou os cinco exemplos tanto pelo comando completo quanto pelo atalho. O argumento com espaços chegou ao SDK e o filtro vazio devolveu saída 8. A consulta do NuGet não apontou pacotes vulneráveis nas fontes usadas na data.
- Com `./m watch` e uma edição no computador, `/pronto` respondeu “oficina”, depois “oficina-teste” e novamente “oficina”. Verificamos os símbolos de depuração da API e a execução sem privilégios. A mensagem sobre o manifesto de arquivos estáticos não impediu as duas recargas. O SDK também indicou dificuldade ao verificar workloads na primeira instalação. A compilação e os testes não exigiram workloads adicionais.
- A verificação HTTP conservou o hash do banco de estudo durante a execução dos testes da API. O caso de R$ 180 permaneceu aceito, coberto e liberado na versão 1 após parar e retomar a bancada com o mesmo volume.
- Tanto o ensaio com o Compose por extenso quanto `./m wire` confirmaram os conflitos, uma liberação da versão 2 e um único cartão no painel.
- O leitor local com Node 26 passou nos 14 testes com acesso ao R2 desativado. No Chromium a 360 px, conferimos busca, sumário, 13 capítulos, 26 links internos e a igualdade dos 119 blocos de código com o Markdown. Copiamos o primeiro bloco de cada capítulo e comparamos o conteúdo.

## Abrir a oficina de novo

Na etapa 7, compare as quatro linhas do teste de retomada com [o caminho da consulta](diagramas/amanha.mmd). O validador também apaga a lembrança do aceite só na ordem em uma cópia descartável. A proposta ainda se lembra dele. O teste exige a liberação após a segunda chamada e detecta a diferença. Nas etapas 9 e 11 a conferência alcança o arquivo e o painel. O projeto final reúne 65 casos. A tabela acima separa os totais por etapa.

### Revisão de 20/12/2026 · descrição da proposta

No .NET 10, o capítulo 12 separa campos obrigatórios de referências não anuláveis. `Escopo` rejeita [NUL no texto](https://www.sqlite.org/nulinstr.html) desde a etapa 02, inclusive fora da API. A mutação em `scripts/validar.sh` remove essa condição. Na etapa 12, verifique o estado da confirmação recebida antes dos pedidos inválidos nas duas ordens. A prova de rede faz a tentativa após o aceite e antes da cobertura. A regra trata esse caractere específico e não resolve equivalência geral de textos.
