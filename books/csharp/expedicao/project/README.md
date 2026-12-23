# Expedição · Testes de APIs em .NET

Projeto de referência dos [18 capítulos em português](../pt-br/Sum%C3%A1rio.md). A referência mostra a versão final. O capítulo 1 conserva intencionalmente uma emissão duplicada. A cada etapa há uma promessa a verificar e um defeito que poderia passar despercebido. Para reconstruir o projeto com os arquivos exatos de um capítulo, use o procedimento mais abaixo.

## Trabalhe com a referência

Use um editor, Bash 4 ou superior e Docker com Compose para containers Linux. Execute os comandos nesta pasta, com usuário comum. O primeiro uso requer acesso aos registros de imagens e pacotes. A API e o cliente da prova não usam a internet para emitir etiquetas. Só há dados fictícios.

```bash
# Máquina, em project/
./m help
./m up
./m dotnet --version
./m dotnet restore Shipping.slnx
./m build -warnaserror
./m test --minimum-expected-tests 37
./m only RetryTests
./m only HttpTests
./m run
```

`./m up` cria `.env` com os IDs locais se o arquivo ainda não existir. No segundo terminal, use `docker compose exec dev bash` ou `./m shell`.

```bash
# dev B
base=http://127.0.0.1:5097
curl -fsS "$base/pronto" | jq .
curl -fsS -X POST "$base/cotacoes/501" | jq .
data='{"shipment":"11111111-1111-4111-8111-111111111111","grams":500}'
curl -fsS "$base/etiquetas" --json "$data" | jq .
curl -fsS "$base/etiquetas" --json "$data" | jq .
exit
```

Espere `expedicao`, um preço de 1.440 centavos e dois números de etiqueta iguais. Pare a API com Ctrl+C. Use `./m watch` no lugar de `./m run` durante uma edição. Confira a linha de escuta, a resposta HTTP e a primeira asserção que falhou antes de alterar uma expectativa. Para inspecionar uma seleção, use `./m test --filter-class PostageTests --output Detailed`. Se nenhuma classe for encontrada, `./m only` sinaliza erro.

| Máquina | O que o comando faz |
| --- | --- |
| `./m shell` | Abre Bash em `/work`. Dentro dele use `dotnet` diretamente |
| `./m dotnet new console --dry-run -o 'pasta de teste'` | Encaminha argumentos livres ao SDK, inclusive espaços |
| `./m build` | Executa `docker compose exec dev dotnet build tests/Checks` e compila a API por referência |
| `./m test` | Executa `docker compose exec dev dotnet test --project tests/Checks` em modo Microsoft.Testing.Platform |
| `./m only QuoteTests` | Seleciona uma classe com `--filter-class` e exige pelo menos um teste |
| `./m wire` | Constrói a imagem Release e chama o Kestrel a partir de outro container |
| `./m down` | Para a bancada, conservando os arquivos e o volume de cache do SDK |

Para retomar, rode `./m up`. No perfil padrão, a cada reinício da API, as etiquetas e cotações em memória desaparecem. Em outra cópia, escolha um nome e uma porta distintos com `COMPOSE_PROJECT_NAME` e `EXP_PORT`. Só muda a porta do computador. O endereço interno de desenvolvimento usa 5097. Se o editor não preservou a permissão, use `chmod +x m`.

## Confira a imagem em uma rede descartável

```bash
# Máquina
./m down
./m wire
echo $?
```

A prova também roda sem uma partida anterior. O projeto Compose temporário usa o arquivo `compose.prova.yaml` e nome próprio. O cliente recebe `scripts/rede.sh` para leitura. A API usa a imagem de runtime como usuário sem privilégios na porta 8080 interna. Os dois grupos de verificações devem passar. A saída normal e a saída por falha acionam a limpeza do projeto temporário. Os [comandos completos do capítulo 7](../pt-br/07%20-%20O%20pacote%20que%20saiu%20da%20m%C3%A1quina.md) permitem investigar cada passo.

## Execute as provas da segunda metade

Em `project/`, os scripts `contract` e `metrics` usam o SDK em `dev`. Os demais constroem uma imagem Release e abrem projetos Compose próprios. Se preferir os comandos completos abaixo, execute cada um uma vez. O atalho da mesma linha repete a prova.

| Máquina | Atalho | Resultado esperado |
| --- | --- | --- |
| `docker compose exec dev bash scripts/contract.sh` | `./m contract` | Projeção OpenAPI aprovada e interação Pact confirmada no Kestrel |
| `docker compose exec dev bash scripts/metrics.sh` | `./m metrics` | NUnit, MSTest, cobertura e a troca de sinal detectada pelo segundo conjunto de dados |
| `bash scripts/db.sh` | `./m db` | PostgreSQL, disputa pela chave, falhas no parceiro, reinício e reentrega com Redis |
| `bash scripts/browser.sh` | `./m browser` | Cinco envios reais da página, uma interrupção e quatro respostas incoerentes simuladas em Chromium |
| `bash scripts/load.sh` | `./m load` | k6 verifica o tempo, o volume e os pares de respostas na rede descartável |
| `bash scripts/rehearse.sh` | `./m rehearse` | Reversão recusada quando há dados e aceita após remover apenas a marca fictícia |

```bash
# Máquina, em project/
./m up
./m build -warnaserror
./m test --no-build --minimum-expected-tests 37
./m contract
./m metrics
./m down
./m wire
./m db
./m browser
./m load
./m rehearse
```

- A rotina `db` encerra à força apenas o serviço `gateway` do seu laboratório. A tentativa de 803 g conserva os quatro segundos. Só na prova de queda de 804 g o roteiro recria o gateway com 90 segundos por tentativa, espera a confirmação da gravação e verifica o encerramento da conexão (curl 52 ou 56). Exija as confirmações posteriores e código de saída zero para aceitar a prova.
- `metrics` monta uma cópia em uma pasta temporária e inclui o `Postage.cs` efetivo. Os diretórios de `labs/Metrics` são modelos. As porcentagens referem-se ao recorte MSTest da regra. O Stryker 5.2.0 indica que seu executor MTP está em prévia.
- O banco começa vazio e a senha de laboratório nasce a cada partida. O encerramento normal ou por erro remove os volumes desse projeto temporário. Em caso de interrupção externa do Docker, confira o nome com `docker compose ls -a`. Localize o nome completo impresso no início do ensaio, incluindo o UUID, confirme os recursos e limite qualquer limpeza àquele projeto. Não remova o volume de perfil da bancada de estudo.
- Para usar a página manualmente, inicie `./m up` e `./m run`, abra `http://127.0.0.1:5097/balcao` e use uma remessa como `11111111-1111-4111-8111-111111111111`. As conferências privadas usam tíquetes criados dentro dos testes. A página de emissão não autentica usuários.

## Reconstrua o texto em uma pasta vazia

Mantenha `../pt-br` ao lado do projeto. O gerador lê somente os marcadores de arquivos e substituições. Ele verifica destinos, rejeita substituições ambíguas e compara o estado final com os fontes da referência. Os comandos de terminal do Markdown não são executados. Revise os arquivos antes de rodar. Use um nome livre para o ensaio abaixo. A limpeza remove os volumes desse projeto descartável.

```bash
# Máquina, em project/
(
  set -eu
  trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="exp-editorial-${trial_id:?}"
  echo "Ensaio $COMPOSE_PROJECT_NAME"
  trap 'docker compose down --volumes --rmi local' EXIT
  docker compose run --rm --build --no-deps -T \
    -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh
)
```

As etapas compilam separadamente. As falhas esperadas são inseridas apenas nas cópias temporárias. Um teste que passa com o defeito, um erro de compilação ou uma falha por outro motivo interrompem a prova. Nas etapas 07 e 09 o verificador usa uma porta livre para chegar ao Kestrel. Os ensaios que orquestram outros containers ficam na sequência acima para que o container de validação dispense o socket do Docker.

| Etapa | Casos | Defeito ou risco | Evidência |
| --- | ---: | --- | --- |
| 01 | 1 | Emissão duplicada ainda passa | Compare os números de duas respostas com o teste de caminho feliz |
| 02 | 4 | Chave por tentativa | `RetryTests` mede duas etiquetas após uma resposta perdida |
| 03 | 17 | Divisão com arredondamento para baixo | `PostageTests` acusa o primeiro grama acima da franquia |
| 04 | 20 | Aceitar a cotação na expiração | `QuoteTests` espera ausência no instante de corte |
| 05 | 23 | Desconto indevido em uma faixa | `PostageProperties` reduz o caso a 1.001 g e `PostageTests` confirma o preço correto |
| 06 | 28 | Retornar 400 no lugar de 409 | `HttpTests` reprova a decisão HTTP mesmo com o domínio intacto |
| 07 | 28 e rede | Porta diferente da anunciada | `./m wire` detecta a indisponibilidade. O teste em memória não usa a porta |
| 08 | 29 | Renomear o preço no JSON | `HttpTests` lê o tipo compartilhado e `SnapshotTests` rejeita o nome novo |
| 09 | 29 e pacto | Gramas divididos por mil no servidor | A projeção do OpenAPI passa e o Pact acusa o valor errado |
| 10 | 29 e banco | Dois envios simultâneos e um peso inválido | Restrição, rollback e conferência do número no banco para duas caixas do mesmo peso |
| 11 | 29 e parceiro | Resposta perdida, ilegível, atrasada ou interrompida | Oito confirmações, cinco linhas de 801 a 805 g e recusa da confirmação com peso adulterado |
| 12 | 36 | Gravação escondida por uma recusa | `AccessTests` detecta efeito apesar do 404 correto |
| 13 | 36 e broker | Falta de confirmação da mensagem | Uma pendência, reentrega, mesmo número e zero pendências |
| 14 | 37 | Chamada HTTP no núcleo | `ArchitectureTests` aponta o construtor mesmo com `RetryTests` aprovado |
| 15 | 37 e navegador | Mensagem de conflito trocada | Playwright cobra o aviso do 409, bloqueio dos campos e retomada após queda |
| 16 | 37 e medições | Soma vira subtração | O mutante sobrevive com 500 g e é detectado com 501 g |
| 17 | 37 e carga | Peso esperado errado no cliente | O par e o primeiro número por operador devem concordar ao longo da execução |
| 18 | 37 e migração | Perda de uma impressão | A reversão é bloqueada com a mensagem específica e o dado continua presente |

## Recupere uma única etapa

Escolha de `01` a `18`. O gerador recusa um destino que já existe. Este exemplo retoma o fim do capítulo 11. Ele monta uma cópia com os arquivos ensinados até ali e usa um novo projeto Compose, sem compartilhar a porta da referência.

```bash
# Máquina, em project/
(
  set -eu
  trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="exp-etapa-${trial_id:?}"
  export DEV_UID=$(id -u) DEV_GID=$(id -g)
  echo "Ensaio $COMPOSE_PROJECT_NAME"
  (
    trap 'docker compose down --volumes --rmi local' EXIT
    docker compose run --rm --build --no-deps -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 11
  )
  cd etapas/11
  export COMPOSE_PROJECT_NAME="exp-onze-$trial_id" EXP_PORT=5098
  echo "Ensaio $COMPOSE_PROJECT_NAME"
  trap 'docker compose down --volumes --rmi local' EXIT
  ./m up
  ./m test --minimum-expected-tests 29
)
```

O filtro `only` aparece na etapa 02. A solução `Shipping.slnx` entra na 06. A prova `wire` existe a partir da 07. Para começar sem arquivos, use o [capítulo 1](../pt-br/01%20-%20O%20teste%20verde%20e%20as%20duas%20etiquetas.md).

## Onde as evidências terminam

A aplicação de estudo é local. O fluxo de emissão é público. A autorização está restrita às conferências e o teste de cookie começa com um tíquete da fábrica. A transportadora simulada não cobra dinheiro. A página e o k6 usam a imagem com o depósito em memória. O PostgreSQL e o Redis são serviços reais nos ensaios indicados. A infraestrutura é criada por Compose na máquina para dispensar acesso do SDK ao daemon Docker. Os scripts do parceiro e da mensageria usam dados controlados e um protocolo mínimo. Não há prova de persistência do próprio broker, de envio físico ou de capacidade em produção.

## Verificações locais de 17 de dezembro de 2026

Ambiente Linux com Docker Engine 29.10.2, Compose 5.8.1, SDK 10.0.405 e runtime ASP.NET Core 10.0.16. A suíte usa xUnit.net v3 pelo pacote 4.0.4, Microsoft.Testing.Platform, Microsoft.Extensions.TimeProvider.Testing 10.11.1, FsCheck.Xunit.v3 3.6.0 e Microsoft.AspNetCore.Mvc.Testing 10.0.16.

- A emissão inicial devolveu 1 e 2. Depois da correção devolveu 1 e 1. Mover a chave apenas para dentro de `Send` preservou a repetição interna e quebrou os dois casos de novas chamadas.
- A divisão inteira incorreta falhou em 501, 749 e 751 g. Com um desconto indevido, os treze exemplos iniciais passaram. A geração reduziu 1.858 g para 1.001 g em seis passos. A reprodução com semente falhou na primeira tentativa. O exemplo fixo detectou 1.680 em vez de 1.920 centavos.
- Trocar o limite exclusivo pelo inclusivo quebrou os dois testes de relógio. O exercício com o dublê adicional passou em uma cópia. O erro de status foi detectado no cliente em memória.
- A simulação de projeto com nome contendo espaços e a falha por projeto ausente preservaram os argumentos e os códigos de saída. Um filtro inexistente terminou com código 8. A recarga observou a alteração e a restauração do identificador em `/pronto`. A suíte passou depois de parar e retomar a bancada.
- A prova com Kestrel via rede passou na pasta de trabalho e em uma cópia sem artefatos nem perfil de desenvolvimento. A etapa 05 recuperada passou com 23 casos. Ao mudar a porta do servidor para 8081, os 28 testes da etapa 07 continuaram aprovados e o cliente de rede sinalizou indisponibilidade. Após a restauração de 8080, os dois grupos da prova voltaram a passar.
- O perfil novo do SDK pode avisar sobre a verificação de workloads opcionais. A restauração e a compilação são verificadas separadamente.
- O segundo bloco usa OpenAPI 10.0.16, PactNet 5.1.0, Npgsql 10.0.4, PostgreSQL 18.7, Redis 8.6.10, Mono.Cecil 0.11.6, Playwright Core 1.66.0 com Chromium, NUnit 4.6.1, MSTest.Sdk 4.5.3, Stryker.NET 5.2.0 e k6 2.4.0.
- Exercícios em cópias isoladas reproduziram o campo renomeado, a mudança de unidade, a gravação após recusa, a dependência proibida, a mensagem incorreta e as verificações funcionais de carga reprovadas.
- Na medição da tarifa os dois conjuntos MSTest obtiveram 100% de linhas e 50% de ramos. A pontuação de mutação passou de 50,00% para 71,43%. A primeira carga local conferiu 312 pares, com 624 requisições sem falha HTTP e p95 de 2,06 ms. Os tempos variam por máquina.
- As 18 etapas reconstruídas a partir do Markdown conferiram 59 arquivos com a referência. Na etapa 14, a mensagem completa mostrou a chamada de `Desk.Send` para o construtor de `HttpClient`. A etapa 11, recuperada em separado, passou com 29 casos e o pacto local.
- Uma cópia limpa executou os 37 casos xUnit e as rotinas de contrato, medição, rede, banco, navegador, carga e migração. Duas chamadas concorrentes devolveram o mesmo número. O parceiro confirmou sete pedidos nas quatro histórias de falha e o banco preservou quatro etiquetas. A mensagem repetida terminou sem pendências. A migração preservou a etiqueta após recriar a API.
- No leitor em Docker com Node 26, os 14 testes passaram com R2 desativado. O Chromium conferiu as 19 páginas a 360 px, os 35 links internos e a correspondência dos 204 blocos com o Markdown. Verificamos a cópia do primeiro bloco em cada capítulo e o redirecionamento sem sessão.

## Perda, conflito e recuperação

A [aula 2](../pt-br/02%20-%20Uma%20resposta%20perdida%2C%20uma%20etiqueta.md) distingue dois defeitos. Trocar a chave gera etiquetas adicionais. Zerar o número devolvido após a perda conserva a contagem, mas muda a resposta. A reconstrução exige falha nos dois ensaios independentes. No roteiro de rede e no navegador, 501, 501, 502 e 501 gramas devem produzir respectivamente sucesso, repetição, conflito e recuperação da etiqueta original. [Fonte da figura](diagramas/perda.mmd).

### Revisão de 20/12/2026 · conferência privada

A referência do SDK 10.0.405 no contêiner inclui `DisableCookieRedirect`. O capítulo 12 aplica a [política de resposta por grupo](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/api-endpoint-auth?view=aspnetcore-10.0). A suíte mantém as sete linhas de identidade e recurso. Nas duas de titulares, confira o estado logo após a leitura e após cada PUT sem confirmação afirmativa. Em `scripts/validar.sh`, a remoção do teste do cabeçalho deve produzir `204` indevido, antes da mutação que grava no ramo de recusa. O cliente em memória não exerce o navegador.

O esquema padrão mantém `Location` no desafio 401. O teste confere a URL do mesmo servidor e o caminho de retorno codificado, além do status. A primeira contraprova substitui o desafio por 302. A seguinte remove `X-Confirm` e a última simula uma gravação durante a recusa.
