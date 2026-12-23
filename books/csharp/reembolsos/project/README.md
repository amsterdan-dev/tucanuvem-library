# Reembolsos · Clean Architecture em ASP.NET Core

Projeto final dos [13 capítulos em português](../pt-br/Sum%C3%A1rio.md). Para construir aos poucos, acompanhe o livro em uma pasta vazia ou recupere o fim de uma etapa. Na referência pronta, os dois programas compartilham o arquivo de estudo da bancada.

Uma corrida de Lia aparece no celular e no arquivo do turno. A prova é conseguir identificar qual entrada venceu, confirmar um único lançamento e obter a segunda via sem fazer outra solicitação. O sistema trabalha com dados fictícios e não transfere dinheiro.

## Primeira partida

Use editor, Bash e Docker com Compose para containers Linux. Reserve internet para o primeiro download das imagens e dos pacotes. Execute os comandos da máquina na raiz de `project/`. Se necessário, recupere a permissão com `chmod +x m`. Reserve um nome de Compose e uma porta livres. Mantenha os mesmos valores em A e B.

```bash
# Máquina A
export COMPOSE_PROJECT_NAME=reembolsos-estudo
export REEMBOLSOS_PORT=5570
./m help
./m up
./m dotnet --version
./m dotnet restore Reembolsos.slnx
./m build -warnaserror
./m test --no-build --minimum-expected-tests 70
./m mapa
./m watch
```

Confira o SDK 10.0.405, 70 casos no conjunto e seis verificações do mapa. A bancada cria um `.env` com os IDs de usuário e grupo se ele ainda não existir. O último comando mantém a API em execução. Ela aparece no loopback do computador. A porta interna continua sendo 5570 mesmo ao alterar a porta da máquina.

## Envie a mesma despesa pelos dois canais

Para reproduzir o primeiro turno, use um projeto com volume novo. No segundo terminal, entre na bancada para fazer o primeiro pedido.

```bash
# Máquina B
export COMPOSE_PROJECT_NAME=reembolsos-estudo
export REEMBOLSOS_PORT=5570
docker compose exec dev bash
```

```bash
# dev
set -o pipefail
base=http://localhost:5570
curl -fsS -X POST -H 'X-Operador: lia' "$base/despesas/41/reembolsos" | jq .
exit
```

O valor esperado é 4.280 centavos. Execute o arquivo uma vez. Use o atalho ou a forma completa da tabela mais abaixo.

```bash
# Máquina B
rc=0
./m lote lia "amostras/turno A.jsonl" || rc=$?
echo "$rc"
./m shell
```

Confira a sequência `Repetido`, `Repetido`, `Proibido`, `Invalida` e `Registrado`. A saída 3 pede atenção ao relatório. Em uma segunda execução com a mesma base, a última linha também aparece como repetida.

```bash
# dev
set -o pipefail
base=http://localhost:5570
curl -sS -X POST -H 'X-Operador: lia' -o /dev/null -w '%{http_code}\n' "$base/despesas/43/reembolsos"
curl -fsS -H 'X-Operador: lia' "$base/meus-reembolsos" | jq .
curl -fsS -H 'X-Operador: lia' "$base/meus-reembolsos/43/comprovante"
exit
```

Espere 409 na repetição da 43, duas linhas no extrato de Lia e “Despesa 43 | R$ 8,70” no comprovante. Se algo divergir, confira o nome do projeto Compose e o caminho `ArquivoReembolsos` nos dois processos. Interrompa a recarga com Ctrl+C em A.

| Saída do importador | Decisão |
| ---: | --- |
| 0 | Nenhuma linha recusada |
| 2 | Revisar a linha de comando ou a identidade simulada |
| 3 | Conferir os resultados por linha |
| 4 | Verificar o acesso ao arquivo |
| 5 | Investigar a falha SQLite e conferir o que já foi gravado |

## Comandos completos e atalhos

O livro introduz cada operação antes de estender o script. Aqui você pode escolher a forma mais conveniente.

| Comando na máquina | Atalho |
| --- | --- |
| `docker compose up -d --build --wait` com o `.env` preparado | `./m up` |
| `docker compose exec dev bash` | `./m shell` |
| `docker compose exec dev dotnet new classlib --dry-run -o "meu recibo"` | `./m dotnet new classlib --dry-run -o "meu recibo"` |
| `docker compose exec dev dotnet build tests/Checks -warnaserror` | `./m build -warnaserror` |
| `docker compose exec dev dotnet test --project tests/Checks` | `./m test` |
| `docker compose exec dev dotnet test --project tests/Checks --filter-class CanaisTests --minimum-expected-tests 1` | `./m only CanaisTests` |
| `docker compose exec dev dotnet run --project src/Lote -- lia "amostras/turno A.jsonl"` | `./m lote lia "amostras/turno A.jsonl"` |
| `docker compose exec dev dotnet test --project tests/Checks --filter-class MapaTests --output Detailed --minimum-expected-tests 6` | `./m mapa` |
| `docker compose exec dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5570` | `./m watch` |
| `docker compose down` | `./m down` |

`./m dotnet` repassa argumentos para a CLI. Em `./m shell` use diretamente `dotnet`. Para investigar uma divergência, filtre a classe e leia a primeira comparação da saída detalhada. Para consultar as dependências e os avisos do NuGet, use `./m dotnet list tests/Checks package --vulnerable --include-transitive`.

## Pausa e isolamento

`./m down` preserva o cache e `/state/student/reembolsos.db` no volume `perfil`. Retome com `./m up` e `./m watch` no projeto original. Para repetir o turno com outra base sem apagar a anterior, escolha outro nome de Compose. Para descartar **o banco e o cache** da bancada atual, confirme o nome antes de usar `docker compose down --volumes`.

Na aula 8, se a inclusão do pagamento afetar zero linhas, o adaptador procura o código na mesma transação. Só devolve repetição se encontrar o pagamento. A escrita da auditoria precisa afetar uma linha. O gatilho que lança erro e o que ignora a inserção levam à reversão do pagamento. Em 9, ambos interrompem o lote com código 5. Depois do reparo, o teste repete o arquivo e confere as respostas dos três pedidos e os dois pagamentos. Outro ensaio silencia a própria inclusão do pagamento. A API responde 500 e o lote para na primeira linha com saída 5. Removido o gatilho, o lote registra as duas despesas e só então repetir a primeira pela API resulta em 409.

Cada servidor de teste aponta para um arquivo temporário exclusivo. No teste dos dois canais o importador recebe esse mesmo arquivo. O ensaio de rede usa outro volume, descartável. Nenhum serviço precisa do socket do Docker.

## Continuar por um capítulo

Use uma cópia intacta do projeto com a pasta `../pt-br` ao lado de `project/`. Antes de extrair uma etapa, o verificador confere a versão final e os dois arquivos de retomada. Se já fez experiências na referência, preserve-as e extraia a etapa de uma cópia limpa. Com a bancada configurada e a imagem de desenvolvimento pronta, extraia uma etapa de `01` a `13`. O exemplo retoma o fim do capítulo 7 para começar a auditoria do capítulo 8.

```bash
# Máquina
(
  set -eu
  docker compose run --rm --no-deps -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 07
  cd etapas/07
  export COMPOSE_PROJECT_NAME=reembolsos-canais
  export REEMBOLSOS_PORT=5571
  ./m up
  trap './m down' EXIT
  ./m only CanaisTests
)
```

A rotina recusa um destino existente. Para preservar alterações, mantenha sua cópia fora de `etapas/`, pasta ignorada pelo Git. O subshell permite voltar à configuração original ao fim da atividade.

## Mapa das provas

| Capítulo | Total | Defeito introduzido em uma cópia |
| --- | ---: | --- |
| 01 | 4 | Responder sucesso ao segundo clique |
| 02 | 11 | Não marcar a despesa reembolsada |
| 03 | 15 | Inverter a interpretação da tentativa de gravar |
| 04 | 20 | Esquecer a autorização na aplicação |
| 05 | 31 | Aceitar duas chaves iguais na mesma linha |
| 06 | 37 | Inverter os resultados do lote |
| 07 | 40 | Aceitar uma escrita que não afetou nenhuma linha |
| 08 | 43 | Fixar a data e, em outra cópia, aceitar zero linhas na auditoria |
| 09 | 48 | Informar repetição sem pagamento ou tratar falha técnica como recusa de negócio |
| 10 | 51 | Trocar o valor pago pelo cadastrado ou excluir pagamentos anteriores à auditoria |
| 11 | 57 | Usar o valor cadastrado no recibo ou retirar o filtro do titular |
| 12 | 67 | Restaurar o teste do formato anterior ou ligar Importacao a Infra |
| 13 | 70 | Permitir armazenamento privado das leituras ou ligar o emissor antigo |

## Reconstrução editorial

A partir da pasta `project/`, reserve alguns minutos para a reconstrução. Os fontes e o texto ficam montados para leitura. O extrator reconhece somente marcadores de arquivo e substituições, confere os caminhos previstos e recusa trechos ambíguos. Os terminais impressos no Markdown não são executados pelo extrator.

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="reembolsos-editorial-${id:?}"
  trap 'docker compose down --volumes --rmi local' EXIT
  docker compose run --rm --build --no-deps -T \
    -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh
)
```

A rotina compara 47 arquivos com a referência, compila cada capítulo com avisos tratados como erros e exige o total de testes previsto. Depois altera uma cópia temporária e exige código 2, identificação do teste e sinal específico da falha. Na etapa 06, a última linha válida da amostra precisa aparecer como registrada e o lote ainda deve informar saída 3 pelas recusas anteriores. São 19 alterações intencionais distribuídas pelas 13 etapas, incluindo um carimbo ignorado sem erro do banco.

## Prova com executáveis Release

Reserve um nome exclusivo. Execute a limpeza inclusive se o primeiro comando falhar.

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="reembolsos-ensaio-${id:?}"
  echo "Ensaio $project"
  trap 'docker compose -p "$project" -f compose.rede.yaml down --volumes --rmi local' EXIT
  docker compose -p "$project" -f compose.rede.yaml up --build --abort-on-container-exit --exit-code-from client
)
```

Como alternativa, `./m wire` escolhe o nome e solicita a limpeza na saída. O cliente em outro container testa a rota de prontidão, as recusas 401 e 403, as duas ordens de chegada dos lançamentos, as duas linhas do relatório em ordem, os dois extratos, os três recibos de uma única linha e o carimbo da 42. Espere “Uma vez por despesa, nas duas direções.” e código zero. A disputa com tarefas e leituras da mesma fotografia fica em `FalhaTests`.

## Limites do projeto

O cabeçalho `X-Operador` e o argumento da CLI simulam identidades. Qualquer operador local pode escolher Lia ou Rui. A aplicação assume cadastro imutável, um lançamento integral por despesa e arquivos pequenos de treinamento. O piloto não inclui autenticação real, transferências bancárias, reembolsos parciais, migrações de produção ou testes de carga. A trilha guarda pagamentos confirmados e não registra todas as tentativas. O uso do mesmo SQLite em dois containers pressupõe um volume local na mesma máquina.

## Ensaios de 17 de dezembro de 2026

A bancada usou Linux amd64, Docker 29.10.2, Compose 5.8.1, .NET SDK 10.0.405, ASP.NET Core e Microsoft.Data.Sqlite 10.0.16, xUnit v3 4.0.4 e Node 26.14.0 no leitor.

- Os 13 estados reconstruídos do Markdown coincidiram com as etapas desenvolvidas em sequência. Os 47 arquivos finais ensinados conferem com a referência. As configurações Compose e a sintaxe de 35 blocos de terminal do livro e do guia foram verificadas.
- A primeira partida em pasta vazia e a cópia limpa passaram pelos testes. A cópia limpa executou os 63 casos antes e depois da retomada. O capítulo 7 extraído passou nos três testes de canais em outra bancada. Uma segunda extração recusou o destino existente.
- Os comandos completos e os atalhos preservaram argumentos com espaços e produziram o mesmo relatório do lote com saída 3 na etapa 6. O filtro vazio terminou com saída 8 e as duas formas de verificar o mapa executaram seis casos. A consulta de dependências do NuGet não apontou pacotes vulneráveis nas fontes usadas na data.
- O SDK informou dificuldade ao verificar workloads na primeira instalação. A compilação não exigiu cargas adicionais. O aviso do `dotnet watch` sobre o manifesto de arquivos estáticos não impediu a recarga do código C#. A resposta mudou de “Despesa” para “Gasto” e voltou. A retomada preservou o comprovante de R$ 8,70. Conferimos o usuário sem privilégios, os símbolos de depuração da API e o mesmo hash do banco de estudo antes e depois da suíte.
- O comando completo de rede e `./m wire` reconheceram a segunda tentativa nos dois sentidos. O extrato de Lia conservou dois lançamentos, um por canal, com total de R$ 51,50.
- A reconstrução editorial compilou as 13 etapas, conferiu os totais exatos em cada uma e detectou os 13 defeitos pelos testes previstos.
- O leitor local passou nos 14 testes com acesso ao R2 desativado. Conferimos a busca, o sumário, os 13 capítulos e os 26 links internos em Chromium com largura de 360 px. Os 191 blocos renderizados coincidiram com o Markdown. O primeiro bloco de cada capítulo também foi copiado e comparado com a origem.

## Revisão de 20/12/2026

ASP.NET Core 10, aula 13. O caso `LeiturasPessoaisRecusamArmazenamento` exige a política da [RFC 9111, seção 5.2.2.5](https://www.rfc-editor.org/rfc/rfc9111.html#section-5.2.2.5) no extrato e no comprovante, inclusive no 404 de outro titular. A contraprova mantém os status e troca a política por `private`. A inspeção termina nos cabeçalhos do servidor de teste.
