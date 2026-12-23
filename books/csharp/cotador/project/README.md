# Cotador · Padrões de projeto para backends em C#

Projeto dos [13 capítulos em português](../pt-br/Sum%C3%A1rio.md). A pasta `project/` corresponde ao último capítulo. Para acompanhar a evolução, comece pelo sumário em uma pasta vazia ou extraia qualquer uma das etapas abaixo.

Joana pesa um pacote, consulta parceiros e registra o preço. O operador pode aceitar ou recusar uma cotação existente. Os testes comparam os contratos, a ordem dos cálculos, o SQL efetivamente executado e o comportamento do banco diante de falhas. As empresas, remessas e tarifas são fictícias.

## Primeira partida

Use um editor, Bash e Docker com Compose para containers Linux. Reserve acesso à internet para baixar imagens e pacotes. Na raiz de `project/`, use `chmod +x m` se a cópia tiver perdido a permissão de execução. Se o nome ou a porta estiverem ocupados, escolha outros antes de iniciar e mantenha os mesmos valores nos dois terminais.

```bash
# Máquina A
export COMPOSE_PROJECT_NAME=cotador-estudo
export COTADOR_PORT=5550
./m help
./m up
./m dotnet --version
./m dotnet restore Cotador.slnx
./m build -warnaserror
./m test --no-build --minimum-expected-tests 72
./m sql
./m watch
```

O script cria `.env` com os IDs de usuário e grupo quando necessário. O servidor da bancada responde no loopback do computador. Para consultar pelo cliente do container, mantenha a porta interna 5550.

```bash
# Máquina B
export COMPOSE_PROJECT_NAME=cotador-estudo
export COTADOR_PORT=5550
docker compose exec dev bash
```

```bash
# dev
set -o pipefail
base=http://localhost:5550
curl -fsS "$base/pronto" | jq .
reply=$(curl -fsS -H 'Content-Type: application/json' \
    -d '{"grams":10001,"zone":"serra"}' "$base/cotacoes")
echo "$reply" | jq .
id=$(echo "$reply" | jq -er .id)
curl -fsS -X POST "$base/cotacoes/$id/aceitar" | jq .
curl -fsS "$base/cotacoes/$id" | jq .
exit
```

Espere `serra`, 2.859 centavos e `Accepted` depois da decisão. A criação de outra cotação produz outra chave. Para estudar repetições use a mesma chave. Encerre o acompanhamento com Ctrl+C no terminal A.

| Comando completo na máquina | Atalho |
| --- | --- |
| `docker compose exec dev bash` | `./m shell` |
| `docker compose exec dev dotnet new classlib --dry-run -o "meu frete"` | `./m dotnet new classlib --dry-run -o "meu frete"` |
| `docker compose exec dev dotnet build tests/Checks -warnaserror` | `./m build -warnaserror` |
| `docker compose exec dev dotnet test --project tests/Checks` | `./m test` |
| `docker compose exec dev dotnet test --project tests/Checks --filter-class RouteTests --minimum-expected-tests 1` | `./m only RouteTests` |
| `docker compose exec dev dotnet test --project tests/Checks --filter-class QueryTests --output Detailed --minimum-expected-tests 5` | `./m sql` |

`./m dotnet` repassa argumentos à CLI. Para examinar as dependências use `./m dotnet list tests/Checks package --vulnerable --include-transitive`. Para investigar uma divergência, execute a classe isolada e observe a primeira comparação. Em `./m sql` compare as colunas, o filtro, a ordenação e o limite antes de olhar a duração do teste.

## Persistência e retomada

Use `./m down` para parar. Volte com `./m up` e `./m watch`, mantendo o nome do projeto Compose. O volume `perfil` conserva o cache e `/state/student/cotador.db`. A bancada usa `EnsureCreated` para uma base nova. Se o modelo mudar e você quiser conservar dados, planeje uma migração. Para descartar **todos** os dados fictícios e o cache desta bancada, confirme o nome e execute `docker compose down --volumes`.

Os testes do banco usam uma conexão SQLite em memória por cenário. As fábricas HTTP usam arquivos temporários isolados. O serviço no ensaio de rede usa seu próprio arquivo descartável. Não é preciso montar o socket Docker dentro de nenhum deles.

## Recuperar o fim de um capítulo

Use uma cópia intacta do projeto com `../pt-br` ao lado. Antes de extrair qualquer capítulo, o roteiro compara a referência inteira com a montagem final, inclusive os fontes C# em subpastas. Se já editou a referência, preserve suas alterações e faça a extração a partir de outra cópia limpa. A partir da bancada configurada na raiz de `project/`, extraia o capítulo 9 para repetir a comparação de persistência. Para começar o capítulo 10, por exemplo, esse é o ponto de partida.

```bash
# Máquina
docker compose run --rm --no-deps -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 09
cd etapas/09
export COMPOSE_PROJECT_NAME=cotador-consultas
export COTADOR_PORT=5551
./m up
./m sql
./m down
```

A extração usa `01` a `13` e recusa um destino já existente. Guarde o que quiser preservar fora de `etapas/`. Os comandos seguintes são executados na pasta `project/` original. Em um novo terminal, restabeleça as variáveis da bancada original.

## Mapa de verificação

| Capítulo | Casos | Como experimentar a decisão |
| --- | ---: | --- |
| 01 | 7 | Cobrar outro quilo no limite exato deve quebrar a tabela |
| 02 | 10 | Retirar o adicional da serra altera uma das duas políticas |
| 03 | 21 | O contrato do clube inclui os cinco quilos completos |
| 04 | 27 | A divisão inteira perde o grama do cartão |
| 05 | 30 | O arredondamento de meio centavo segue o contrato |
| 06 | 36 | Inverter promoção e embalagem altera o total |
| 07 | 38 | Uma ação repetida não deve anunciar uma nova decisão |
| 08 | 40 | Outro contexto só vê a escrita confirmada |
| 09 | 45 | As mesmas duas ofertas podem exigir volumes diferentes de dados |
| 10 | 52 | Uma cópia antiga não deve sobrescrever uma decisão já tomada |
| 11 | 63 | Compare a cadeia original e a estendida. Uma aproximação do peso ainda escapa |
| 12 | 72 | A caixa de 567 g revela a aproximação. A API atravessa a decisão completa |
| 13 | 72 | A troca pela cadeia antiga precisa quebrar o pedido da serra |

## Conferência editorial

Execute a partir de `project/`. A rotina monta os fontes e o texto somente para leitura. O script de extração interpreta apenas marcadores de arquivos e substituições, exige caminhos previstos, recusa trechos ambíguos e compara 39 arquivos com a referência. Os comandos de terminal impressos no livro ficam fora dessa interpretação.

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="cotador-editorial-${id:?}"
  trap 'docker compose down --volumes --rmi local' EXIT
  docker compose run --rm --build --no-deps -T \
    -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh
)
```

Reserve alguns minutos. A rotina compila as 13 etapas, compara os totais exatos de testes e testa alterações isoladas nas cópias temporárias. Nos capítulos com falha prevista, exige código 2, nome do teste e sinal esperado. No capítulo 11 a aproximação ainda passa. No 12 a mesma alteração precisa falhar. Os arquivos de estudo ficam intactos.

## Conferência da imagem Release

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="cotador-ensaio-${id:?}"
  echo "Ensaio $project"
  trap 'docker compose -p "$project" -f compose.rede.yaml down --volumes --rmi local' EXIT
  docker compose -p "$project" -f compose.rede.yaml up --build --abort-on-container-exit --exit-code-from client
)
```

Como alternativa, use `./m wire`. O comando usa um nome próprio e solicita a limpeza ao sair. O serviço `client` verifica prontidão, erros de entrada e cobertura, criação, adicional regional, recusa de uma ação inválida sem alterar a cotação, repetição, conflito e leitura final. Espere “Cotação confirmada na imagem Release.” e código zero. Se uma interrupção externa impedir a limpeza, confira o projeto em `docker compose ls` antes de remover somente aquele ensaio.

## Limites do laboratório

O programa usa fornecedores locais e autorização comercial fictícia. A API não autentica o operador. O relatório de pendências é um experimento de persistência acessível pelos testes. A decisão cria uma linha de trabalho local e não envia mensagens para fora. A prova de concorrência intercala dois contextos em ordem conhecida. Para mudar de banco ou implantar esse serviço, reavalie concorrência sob carga, migrações, autenticação, idempotência da criação e entrega de eventos.

## Provas de 17 de dezembro de 2026

Ambiente Linux amd64, Docker 29.10.2, Compose 5.8.1, SDK 10.0.405, ASP.NET Core e EF Core SQLite 10.0.16, xUnit v3 4.0.4. A primeira partida requer rede para obter imagens, pacotes e ferramentas do sistema.

- As 13 pastas extraídas do Markdown foram comparadas com as construções incrementais. Os 39 arquivos ensinados no conjunto final coincidiram com a referência. Os 13 estados compilaram e passaram nos totais indicados. O roteiro confirmou 12 falhas planejadas e a aproximação que ainda passa no capítulo 11.
- A cópia limpa passou nos 59 casos antes e depois da retomada. O capítulo 9 foi recuperado separadamente. A segunda tentativa recusou sobrescrever a pasta. Tanto o comando completo quanto `./m sql` mostraram três consultas e dois limites no SQL observado.
- Conferimos a passagem de argumentos com espaços, o filtro vazio com saída 8, a recarga com edição e restauração da resposta e a preservação do arquivo da bancada durante os testes HTTP. Uma cotação aceita continuou aceita com 2.859 centavos após parar e subir o serviço. A consulta do NuGet não indicou pacotes vulneráveis nas fontes usadas nessa data.
- O comando completo de rede e `./m wire` concluíram o ciclo com 400, 422, 201, 200, 200 e 409, seguidos de leitura da cotação aceita.
- O leitor local em Node 26 passou nos 14 testes com acesso ao R2 desativado. No Chromium a 360 px, a busca, o sumário, os 13 capítulos e os 26 links internos foram conferidos. Os 110 blocos de código coincidiram com o texto. Também conferimos a cópia do primeiro bloco de cada capítulo.

## Um envio interrompido

Nos 72 testes finais, `FalhaNoEnvioMantemCotacaoPendente` exercita o serviço de verdade com SQLite. A primeira gravação verifica o estado antes de inserir o envio. O ensaio de dois aceites exige conflito de concorrência e um único envio depois da repetição. A reconstrução retira a transação externa na cópia descartável da [aula 10](../pt-br/10%20-%20A%20decis%C3%A3o%20que%20ficou%20pela%20metade.md) e exige a falha da leitura de estado. A imagem Release verifica duas propostas iguais, uma aceita e outra recusada. [Fonte da figura da aula 7](diagramas/decisao.mmd).

### Revisão de 20/12/2026 · limites do cadastro e confirmação do envio

No .NET 10, a estratégia do clube valida o maior adicional que ainda cabe em centavos e preserva [soma verificada](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/checked-and-unchecked). O validador retira a guarda na etapa 03 e, na 12, omite a inserção do envio em uma cópia. O teste HTTP confere a coleta em um contexto novo a cada resposta. A prova observa o SQLite local e não exige acesso a um parceiro.
