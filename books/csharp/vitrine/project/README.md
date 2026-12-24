# Vitrine · Desempenho, observabilidade e operação de APIs

Projeto de referência dos [13 capítulos](../pt-br/Sum%C3%A1rio.md). Comece o livro numa pasta vazia para desenvolver a solução em etapas. Use esta pasta para abrir a versão final, recuperar o fim de um capítulo ou conduzir o exercício de plantão.

A primeira loja consulta o catálogo local. A segunda exige disponibilidade em pelo menos um dos dois depósitos. O serviço de estoque é um simulador de 120 ms por chamada. O PostgreSQL, o Redis, o HTTP e o gerador de carga são reais. Trabalhe somente com os dados fictícios e os endereços locais desta bancada.

## Primeira partida

Use um editor, Bash como usuário comum e Docker com Compose para contêineres Linux. Reserve internet para o primeiro download de imagens e pacotes. Entre em `project/`. Recupere a permissão com `chmod +x m` se necessário. Escolha um projeto Compose exclusivo e uma porta livre. Mantenha os dois valores em cada sessão.

```bash
# Máquina A
export COMPOSE_PROJECT_NAME=vitrine-estudo
export VITRINE_PORT=5590
./m help
./m up
./m dotnet --version
./m dotnet restore Vitrine.slnx
./m build -warnaserror
./m test --no-build --minimum-expected-tests 46
./m watch
```

Espere SDK 10.0.405, 46 testes e o anúncio do endereço da API. O script prepara `.env` com os IDs de usuário e grupo e as chaves de laboratório quando ausentes. Preserve o arquivo enquanto usar o banco. Não publique o arquivo nem registre a saída expandida da configuração. O host expõe a API só no loopback. Banco e Redis ficam na rede do Compose.

```bash
# Máquina B
export COMPOSE_PROJECT_NAME=vitrine-estudo
export VITRINE_PORT=5590
./m shell
```

```bash
# dev
curl -fsS http://localhost:5590/vivo
curl -fsS http://localhost:5590/pronto
curl -fsS http://localhost:5590/busca/1 | jq '.[0]'
curl -fsS http://localhost:5590/busca/2 | jq '.[4]'
exit
```

As sondas devem responder `Healthy`. Espere 1.001 centavos para o primeiro produto da loja 1 e 2.005 para o quinto da loja 2. A aplicação da bancada usa o banco `vitrine` com o esquema inicial. `provas` é uma cópia para os testes, criada na primeira partida. As experiências de Redis que alteram o preço usam chaves exclusivas. As migrações e a restauração do capítulo 13 usam um projeto separado.

## Comandos completos e atalhos

| Operação na máquina | Atalho |
| --- | --- |
| `docker compose up -d --build --wait` com o ambiente preparado | `./m up` |
| `docker compose exec dev bash` | `./m shell` |
| `docker compose exec dev dotnet new classlib --dry-run -o "minha vitrine"` | `./m dotnet new classlib --dry-run -o "minha vitrine"` |
| `docker compose exec dev dotnet build tests/Checks -warnaserror` | `./m build -warnaserror` |
| `docker compose exec dev dotnet test --project tests/Checks` | `./m test` |
| `docker compose exec dev dotnet test --project tests/Checks --filter-class RecursosTests --minimum-expected-tests 1` | `./m only RecursosTests` |
| `docker compose exec dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5590` | `./m watch` |
| `docker compose run --rm --no-deps -T carga` | `./m carga` |
| `bash scripts/rede.sh` | `./m wire` |
| `docker compose down` | `./m down` |

Em `./m shell` use a CLI do SDK diretamente. `./m dotnet` também aceita outras opções e preserva os argumentos com espaços. Para ver alocações, execute `./m test --filter-class RecursosTests --output Detailed`. Consulte os avisos do NuGet com `./m dotnet list tests/Checks package --vulnerable --include-transitive`.

## Experimento de latência

Interrompa o servidor de A com Ctrl+C. Para repetir a regressão sem a recarga automática, inicie o processo a seguir. Em B, aqueça as duas lojas com as consultas do início e execute a carga. Repita após encerrar o processo e mudar apenas `Lote=false` para `Lote=true`.

```bash
# Máquina A
docker compose exec dev env Lote=false Cache=off dotnet run --project src/Api --no-launch-profile -- --urls http://0.0.0.0:5590
```

```bash
# Máquina B
./m carga || echo "$?"
```

Espere 99 na versão lenta e sucesso na versão em lote. Procure `VITRINE` com 50 amostras, `n2=5`, `perdidas=0` e `corretas=1`. O gerador pede cinco buscas por segundo por dez segundos. Um décimo vai à loja 2. As taxas `corretas1`, `boas1`, `corretas2` e `boas2` separam erro de conteúdo e atraso por loja. Para reconhecer a regressão prevista, confira se `atrasos2=5` e `boas=0.9`. Assim, todas as cinco buscas fora do prazo pertencem à segunda loja. No lote, espere `atrasos2=0` e `boas=1`. Uma busca boa recebe status 200 e os produtos corretos em menos de 250 ms. A meta curta de 99% exige 50 boas em 50. A meta hipotética do livro se refere a 28 dias. Este ensaio não estima o desempenho mensal.

Para estudar os intervalos, acrescente `Telemetria=true` depois de `env`. Procure o mesmo trace no log JSON e na saída OpenTelemetry. Deixe a exportação de console desligada nas comparações. `Cache` aceita `off`, `local` e `redis`. `Vagas` limita requisições simultâneas de busca por processo. A combinação `Nova=true` exige um banco já migrado. Use o ensaio de rede para experimentá-la.

## Pausa e retomada

Pare a API com Ctrl+C e execute `./m down`. Retome com o mesmo projeto, `./m up` e `./m watch`. Os volumes `dados` e `perfil` guardam o PostgreSQL e os pacotes. O conteúdo do Redis é descartável. Se alterar `db/inicio.sql`, use outro nome de projeto com volume novo para estudar a inicialização. `docker compose down --volumes` remove os dados do projeto selecionado. Confira o nome antes de usá-lo.

## Retomar pelo fim de um capítulo

Mantenha `../pt-br` ao lado de `project/`. Com a imagem de desenvolvimento pronta, escolha uma etapa de `01` a `13`. O comando abaixo extrai a etapa 7 e testa as três provas de recursos. O extrator recusa sobrescrever uma pasta existente. Mantenha a extração dentro dos parênteses para interromper o bloco antes de entrar numa cópia antiga. Escolha um nome de projeto e uma porta livres para essa cópia. `etapas/` é ignorada pelo Git. Guarde alterações que queira manter em outra pasta.

```bash
# Máquina
(
  set -eu
  docker compose run --rm --no-deps -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 07
  cd etapas/07
  export COMPOSE_PROJECT_NAME=vitrine-recursos
  export VITRINE_PORT=5592
  ./m up
  ./m only RecursosTests
  ./m down
)
```

## Mapa de provas

| Capítulo | Total | Decisão exercitada | Defeito introduzido em uma cópia |
| --- | ---: | --- | --- |
| 01 | 4 | Contrato HTTP | Aceitar uma loja inexistente |
| 02 | 11 | Indicador de serviço | Incluir a fronteira de 250 ms |
| 03 | 14 | Sinais da busca | Contar exceção como sucesso |
| 04 | 18 | Página no PostgreSQL | Limitar a quatro produtos |
| 05 | 21 | Regra dos depósitos | Inverter a loja atendida |
| 06 | 25 | Agrupamento | Inverter o modo de consulta |
| 07 | 28 | Conexões e cancelamento | Ignorar a desistência na fila |
| 08 | 32 | Isolamento de cache | Remover a loja da chave |
| 09 | 34 | Segundo nível | Separar os prefixos do Redis por processo |
| 10 | 37 | Saturação | Devolver 503 em vez de 429 |
| 11 | 41 | Configuração | Omitir a conexão com Redis ou aceitar um modo com erro de digitação na partida |
| 12 | 43 | Compatibilidade | Examinar só as colunas antigas na prontidão |
| 13 | 46 | Aceite após restauração | Substituir o código pela posição ou ordenar a resposta e esconder uma inversão |

### O que medir além da resposta

- `SinaisTests` confere o número da loja na métrica e no intervalo de rastreamento. Contar dois rótulos ainda permitiria atribuir uma espera à loja errada.
- `LoteTests` compara a quantidade de chamadas ao estoque com os intervalos e verifica as dez posições, incluindo repetições indevidas. Uma chamada repetida dentro do mesmo intervalo altera o tempo sem alterar os produtos. Em `LocalizaFalha`, confira também o estado de `estoque.consultar` e de `catalogo.buscar` com e sem desistência do chamador.
- `OperacaoTests` exige que outra busca entre depois da liberação da vaga. Em `PerfilTests`, faça duas buscas na mesma instância e outra em uma vizinha. Com o lote ligado, espere três chamadas de estoque em `off`, duas em `local` e uma em `redis`. Um prefixo aleatório separa a experiência. Antes de consultar a vizinha, o teste espera até cinco segundos pela gravação no Redis.

## Reconstrução editorial

Execute na raiz da referência. Os dois diretórios ficam montados para leitura. O extrator só processa as marcações de arquivo e de substituição, confere os caminhos e compara 39 arquivos com a referência. Os terminais do texto ficam fora da execução automática. Cada cópia temporária deve compilar sem avisos e passar no total de casos previsto. A alteração negativa precisa falhar com código 2 no teste esperado e com o sinal de falha indicado. Reserve alguns minutos.

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="vitrine-editorial-${id:?}"
  echo "Ensaio $COMPOSE_PROJECT_NAME"
  BANCO_CHAVE=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
  REDIS_CHAVE=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
  export BANCO_CHAVE REDIS_CHAVE
  trap 'docker compose down --volumes --rmi local' EXIT
  docker compose up -d --wait db redis
  docker compose run --rm --build --no-deps -T \
    -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh
)
```

## Plantão em ambiente descartável

Use `./m wire` sem outra carga concorrente no computador. O roteiro `scripts/rede.sh` cria uma rede interna sem publicar portas, usa um banco exclusivo, limita a API a uma CPU e 384 MiB e remove os recursos do ensaio ao sair. Nenhum serviço monta o socket Docker. Não transfira a instrução de alteração de preço para o banco de estudo.

1. Aplique a expansão com o leitor antigo ativo. Verifique que a candidata nova traz a revisão. A carga lenta precisa falhar pelos limites de latência, com os dados certos. O gerador verifica os cinco produtos em cada resposta das duas lojas, incluindo as revisões durante a versão nova e a ausência delas durante o recuo.
2. Recuar significa recriar o serviço com o contrato anterior, mantendo a coluna. O recuo e a versão nova corrigida devem atender aos limites.
3. Guarde o hash das linhas ordenadas e crie o backup. O dano deliberado deve alterar o hash e fazer a verificação HTTP encerrar com 3. O script exige esses dois sinais. Primeiro ele atribui cada resumo a uma variável. Se a consulta falhar, a atribuição interrompe o ensaio antes da comparação, mesmo que a etapa final do encadeamento calcule um hash da entrada vazia.
4. Restaure em `recuperada`, compare a tabela e mude o alvo da aplicação. Confira as duas lojas e repita a mesma carga. Espere “Dados restaurados e preços conferidos.” e “Ensaio concluído.” com saída zero.
5. Se falhar, identifique a última etapa concluída. Se a API já existir, a rotina de limpeza tenta imprimir o estado, o código de saída e `OOMKilled` antes de remover os recursos. Um processo ainda em execução não tem saída definitiva. Registre as linhas `VITRINE`, as versões, a configuração sem segredos e os códigos de saída. Investigue primeiro perdas de iteração ou dados errados. O [procedimento do capítulo 13](../pt-br/13%20-%20O%20pre%C3%A7o%20que%20sobreviveu%20%C3%A0%20restaura%C3%A7%C3%A3o.md) indica os critérios de retorno.

O ensaio recria um serviço com configurações diferentes da mesma imagem. Admite interrupção. A verificação de parada ocorre sem requisições pendentes. O conjunto fixo não tem autenticação, escrita concorrente, replicação ou recuperação até um instante arbitrário. O backup temporário fica no mesmo contêiner do banco. Ele demonstra recuperação lógica e não protege contra perda da máquina.

## Registro da validação de 17 de dezembro de 2026

Linux amd64, Intel Core i5-1235U, 12 CPUs lógicas e 7,5 GiB disponíveis ao Docker, Docker 29.10.2 e Compose 5.8.1. Usamos .NET SDK 10.0.405, ASP.NET Core 10.0.16, xUnit v3 4.0.4, Npgsql 10.0.4, PostgreSQL 18.7, Redis 8.6.10, k6 2.4.0 e Node 26.14.0 no leitor. As versões de OpenTelemetry e dos pacotes de cache estão em `src/Api/Api.csproj`.

- O percurso começou em pasta vazia. Os 13 estados extraídos do texto coincidiram com os projetos construídos em sequência. A reconstrução compilou todos, confirmou os totais e detectou os 13 defeitos planejados. A etapa 7 extraída passou nos três testes de recursos. Repetir a extração preservou a pasta existente e retornou erro.
- Uma cópia limpa passou nos 44 casos antes e depois de recriar os serviços. A tabela de estudo manteve o mesmo hash. Conferimos o remapeamento de uma porta ocupada, o usuário sem privilégios, os símbolos de depuração, os argumentos com espaços, a saída 8 para o filtro ausente, as configurações Compose e a sintaxe de 44 blocos de terminal. O NuGet não apontou pacotes vulneráveis nas fontes consultadas.
- O SDK registrou dificuldade ao verificar workloads e o `watch` avisou sobre o manifesto de arquivos estáticos. Não foi necessária outra carga de trabalho. A recarga de C# mudou o primeiro preço da segunda loja de 2.001 para 2.201 e de volta a 2.001. Com banco inexistente, `/vivo` permaneceu saudável e `/pronto` devolveu 503.
- Os traces mostraram dez chamadas ao estoque no modo individual e uma em lote. Com cache local, três buscas, incluindo uma após a expiração, provocaram duas chamadas. A conferência das duas instâncias com Redis passou em cinco repetições após tornar explícita a espera pela entrada compartilhada.
- Em Release, a rodada lenta registrou p95 de 1.207,55 ms, o recuo 124,55 ms, a versão corrigida 122,55 ms e a base restaurada 124,55 ms. As quatro rodadas tiveram 50 resultados corretos cada e nenhuma perda de iteração. A alteração proposital foi detectada antes da recuperação. O hash das 20 mil linhas restauradas coincidiu com o original e as verificações HTTP passaram. A aplicação recebeu o sinal de parada e terminou com código zero.
- O leitor passou nos 14 testes com R2 desativado. Em Chromium a 360 px, verificamos busca, navegação, 26 links internos, 176 blocos renderizados e a cópia do primeiro bloco de cada capítulo.

## A vaga e o conteúdo

No [ensaio de espera](diagramas/vaga.mmd), a busca vizinha já está na fila quando a primeira desiste. Confira os preços após devolver a única vaga. Na etapa 8 o validador usa apenas o comprimento do prefixo da chave em cópia descartável. A leitura da loja 2 no novo catálogo deve exigir 4002 e encontrar 1002 com a chave defeituosa.

## Revisão de 20/12/2026

Aula 3, .NET 10. A [convenção de falhas do OpenTelemetry](https://opentelemetry.io/docs/specs/semconv/general/recording-errors/) guia o uso de `Error` e `error.type` no span. Retire `SetStatus` na cópia de prova e verifique `MedeMesmoNaFalha`. A entrada `erro` cobre tanto `IOException` quanto `OperationCanceledException` sem pedido de cancelamento. Retirar o filtro do primeiro `catch` muda o resultado da segunda leitura para `cancelada`. O teste não mede exportação nem retenção de traces.
