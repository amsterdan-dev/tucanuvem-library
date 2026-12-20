# Ingressos · CQRS e Event Sourcing com C# e PostgreSQL

Referência executável dos [13 capítulos](../pt-br/Sum%C3%A1rio.md). O livro começa em uma pasta vazia. Esta pasta contém a aplicação pronta, os testes e o material de conferência de cada etapa. Preserve `pt-br/` ao lado de `project/` para usar a extração do livro.

## Abrir a versão final

Basta um editor, Bash como usuário comum e Docker com Compose para contêineres Linux. Reserve rede para baixar imagens e pacotes. Entre em `project/`. Se o sistema de arquivos perdeu a permissão, rode `chmod +x m`. Mantenha o mesmo nome de projeto e a mesma porta nos dois terminais. Use outro nome se já houver uma bancada com esse identificador.

```bash
# Máquina A
export COMPOSE_PROJECT_NAME=ingressos-estudo INGRESSOS_PORT=5600
./m help
./m up
./m dotnet --version
./m dotnet restore Ingressos.slnx
./m build -warnaserror
./m test --no-build --minimum-expected-tests 50
./m watch
```

Espere o SDK 10.0.405, 50 casos e o anúncio da porta de escuta. O serviço `dev` monta `src` e `tests` para edição e os dois arquivos da raiz usados pelo SDK para leitura. O `.env` permanece fora de `/work`. `perfil` guarda os pacotes e `dados` guarda o cluster PostgreSQL com os bancos `ingressos` e `provas`. A API usa `caixa`. Os testes usam o segundo banco e identificadores novos. Os testes que fabricam lacunas não devem rodar com dados reais. A validação editorial mais abaixo ainda separa o cluster, as chaves, os volumes e a rede da bancada de estudo.

```bash
# Máquina B
export COMPOSE_PROJECT_NAME=ingressos-estudo INGRESSOS_PORT=5600
./m shell
```

```bash
# dev
id=$(cat /proc/sys/kernel/random/uuid)
op=$(cat /proc/sys/kernel/random/uuid)
url="http://localhost:5600/sessoes/$id"
pedido=$(jq -nc --arg op "$op" '{operacao:$op,lugar:3,esperada:0}')
curl -fsS --json "$pedido" "$url/comandos" | jq
curl -fsS "$url" | jq
curl -si "$url?minima=1"
curl -fsS -X POST "$url/projetar" | jq
curl -fsS "$url?minima=1" | jq
curl -fsS "$url/versoes/1" | jq
curl -fsS -X POST "$url/reconstruir" | jq
exit
```

Observe a versão 1 do recibo, o mapa inicial em 0, o 409 e o mapa atualizado sem o 3. No balanço há uma reserva e pico de um lugar ocupado. A reconstrução deve produzir a mesma lista de lugares. O ensaio é local. O perfil Production não expõe os dois POSTs de manutenção. Não há trabalhador automático, autenticação, validação de propriedade por usuário nem cobrança.

## Comandos completos e atalhos

| Operação na máquina | Atalho |
| --- | --- |
| `docker compose up -d --build --wait` com o ambiente preparado e o SQL de leitura do capítulo 8 | `./m up` |
| `docker compose exec dev bash` | `./m shell` |
| `docker compose exec dev dotnet new classlib --dry-run -o "meu ingresso"` | `./m dotnet new classlib --dry-run -o "meu ingresso"` |
| `docker compose exec dev dotnet build tests/Checks -warnaserror` | `./m build -warnaserror` |
| `docker compose exec dev dotnet test --project tests/Checks` | `./m test` |
| `docker compose exec dev dotnet test --project tests/Checks --filter-class RepeticaoTests --minimum-expected-tests 1` | `./m only RepeticaoTests` |
| `docker compose exec dev env StaticWebAssetsEnabled=false DOTNET_WATCH_SUPPRESS_BROWSER_REFRESH=1 dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5600` | `./m watch` |
| `bash scripts/rede.sh` | `./m rede` |
| `docker compose down` | `./m down` |

O `./m up` inclui a preparação de `.env` e aplica `db/leitura.sql` nos dois bancos. O arquivo local contém chaves geradas para o laboratório. Preserve-o enquanto usar esse volume. Não compartilhe sua saída nem a configuração expandida. Dentro de `./m shell`, use `dotnet` diretamente. Na máquina, `./m dotnet` encaminha os argumentos sem alterar as aspas internas de cada valor. `./m only Ausente` deve devolver código 8.

Pare o servidor com Ctrl+C antes de recompilar. `./m down` conserva os volumes da bancada. Retome com as mesmas variáveis, `./m up` e `./m watch`. Em caso de conflito, escolha por exemplo `export INGRESSOS_PORT=5604` em ambos os terminais e rode `./m up`. Só muda a porta da máquina, publicada no loopback. O banco fica na rede do Compose.

## Começar no fim de uma etapa

Com a bancada preparada, extraia o capítulo desejado. Use dois dígitos de 01 a 13. Para fazer o capítulo 8, comece pelo resultado do 7.

```bash
# Máquina, em project
docker compose run --rm --no-deps -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 07
(
    cd etapas/07
    export COMPOSE_PROJECT_NAME=ingressos-retomada07 INGRESSOS_PORT=5602
    ./m up
    ./m only RepeticaoTests
    ./m down
)
```

A segunda tentativa de extrair o mesmo número para uma pasta existente deve falhar. Preserve seu exercício usando outro diretório. O material extraído tem seu próprio `m` e precisa das variáveis de retomada em todos os terminais. Até a etapa 4 não há banco. A preparação da projeção aparece na 8. O ensaio de rede aparece na 13.

## Mapa de provas

Use `./m only Classe` na etapa indicada, com o nome que antecede o ponto. Cada defeito abaixo é injetado apenas em uma cópia temporária na validação completa.

| Etapa | Casos | Observação | Teste | Defeito introduzido |
| --- | --- | --- | --- | --- |
| 1 | 4 | A reserva produz recibo e o pedido fora da sala recebe 400. | `BilheteriaTests.ForaDaSala` | Devolver 200 em pedido inválido |
| 2 | 7 | A venda do 3 invalida a versão usada para pedir o 2. | `ModelosTests.OutraPoltrona` | Aceitar uma versão antiga |
| 3 | 12 | Cancelar A não libera a cadeira de B. | `HistoriaTests.TrocaDeDona` | Ignorar a dona da cadeira |
| 4 | 18 | Um campo ausente difere de um nulo declarado. | `FormatoTests.CampoFaltando` | Aceitar o corpo sem cancelada |
| 5 | 22 | A conexão nova lê os fatos na ordem em que ocorreram. | `BancoTests.Reabrir` | Ler do fim para o começo |
| 6 | 26 | Só uma das duas propostas cabe na posição 1. | `DisputaTests.OperacaoEmDuasPosicoes` | Aceitar zero inserções como sucesso |
| 7 | 30 | Repetir a chave com outra cadeira é conflito. | `RepeticaoTests.CorpoAlterado` | Comparar apenas a operação |
| 8 | 32 | A tela pode atrasar sem autorizar outra venda. | `PainelTests.LeituraAtrasada` | Consultar eventos se faltar a projeção |
| 9 | 35 | O sufixo começa depois da posição do mapa. | `MarcadorTests.SoDepois` | Reincluir o último fato |
| 10 | 38 | A versão mínima inclui a igualdade. | `ReciboTests.Aguarda` | Exigir versão superior |
| 11 | 42 | O pico de ocupação sobrevive aos cancelamentos. | `TempoTests.MesmoMapaOutraSessaoDeVendas` | Guardar só o saldo final |
| 12 | 46 | Uma recuperação inválida reverte a linha inicial. | `ReparoTests.DesfazPrimeiraLinha` | Pular a verificação de identidade |
| 13 | 50 | Zero precisa ser informado mesmo para uma sessão nova. | `ContratoTests.CamposObrigatorios` | Aceitar a omissão da versão esperada |

## Conferência editorial completa

A partir de `project/`, reserve alguns minutos. O script lê somente os blocos de arquivo e as substituições previstas no manifesto de `scripts/etapas.py`. Verifica se o estado final é idêntico ao código ensinado. A suíte exige as contagens exatas de cada etapa. Para aceitar uma falha intencional, exige o código de saída 2, o teste certo e o sinal de asserção esperado. Os comandos dos terminais são demonstrações independentes.

```bash
# Máquina
(
    set -eu
    export COMPOSE_PROJECT_NAME="ingressos-editorial-$$"
    BANCO_CHAVE=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
    ADMIN_CHAVE=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
    export BANCO_CHAVE ADMIN_CHAVE
    # Use uma cópia limpa e sem .env. A validação editorial monta a árvore inteira.
    test ! -e .env || exit 1
    trap 'docker compose down --volumes --rmi local' EXIT
    docker compose up -d --wait db
    for nome in ingressos provas; do
        docker compose exec -T db psql -v ON_ERROR_STOP=1 -U aluno -d "$nome" < db/leitura.sql
    done
    docker compose run --rm --build --no-deps -T -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh
)
```

A montagem da fonte e do livro é somente de leitura. A montagem de `/state` é privativa deste projeto Compose. A reconstrução usa diretórios temporários dentro do contêiner. O descarte do `trap` aplica-se só ao projeto exclusivo do ensaio. Não execute a remoção de volumes com o nome da bancada de estudo.

## Ensaio final em rede

`bash scripts/rede.sh` ou `./m rede` constrói a imagem de execução e prepara um projeto exclusivo sem portas publicadas. Duas APIs usam o mesmo banco. Uma terceira lê a restauração em `restauro`. A sonda compara o recibo original e a repetição, testa o atraso, libera a cadeira, faz outra reserva e consulta o passado. O ensaio termina comparando os eventos e refazendo a projeção. O arquivo de backup temporário e os dois bancos ficam no mesmo contêiner descartável.

Procure as mensagens “200 + 409, recibo repetido, cancelamento e nova reserva” e “Três eventos idênticos nos dois bancos e mapa refeito”. A saída deve ser zero. Nenhum dos roteiros monta o socket do Docker em um contêiner. A imagem de execução usa um usuário sem privilégios. O laboratório verifica a lógica de restauração e não cobre perda física do servidor, troca de cluster, alta disponibilidade ou carga de produção.

## Registro da edição de 17 de dezembro de 2026

- Docker Engine 29.10.2 e Compose 5.8.1 em Linux amd64. SDK .NET 10.0.405, runtime ASP.NET Core 10.0.16, PostgreSQL 18.7, Npgsql 10.0.4 e xUnit v3 4.0.4. A execução usa o Microsoft.Testing.Platform.
- Primeira passagem em pasta vazia com usuário comum. Compilação e testes acumulados nas treze etapas. Os comandos por extenso e os atalhos preservaram um argumento com espaço e o filtro vazio falhou com código 8. O arquivo de símbolos `Api.pdb` foi gerado. A edição da consulta em `watch` mostrou 4, 5 e 4 lugares sem reinício manual. Não houve conexão de depurador de uma IDE.
- Segunda passagem a partir do Markdown em montagem somente de leitura. O extrator comparou os 36 arquivos ensinados com a referência. As 13 etapas somam 361 execuções de casos contando repetições. A suíte final tem 49 casos distintos. Os 13 defeitos foram detectados. A retomada no 07 passou nos quatro casos de repetição e recusou sobrescrever a pasta existente.
- Instalação limpa da referência com conflito intencional de porta e troca do mapeamento. As 49 provas passaram antes e depois da parada. Um recibo gravado pelo HTTP sobreviveu com o mesmo histórico e o mapa persistido. O comando completo do ensaio e o atalho passaram em redes distintas.
- Na primeira restauração de pacotes, o SDK pode informar uma dificuldade ao consultar workloads opcionais. Este projeto não usa cargas de trabalho adicionais. Verifique o sucesso da restauração e da compilação. A recarga desativa recursos estáticos e atualização de páginas HTML só para a API JSON.
- As provas usam dados sintéticos. Não aferimos vazão, tolerância à perda do cluster, outras arquiteturas de processador, Windows ou macOS.

## A cadeira depois da revenda

Na [decisão do capítulo 7](diagramas/segunda-via.mmd), confira o alvo do cancelamento. O validador também o ignora em uma cópia e exige falha no caso da revenda. No capítulo 10 o cliente pede uma segunda via, troca a cadeira indevidamente e consulta o mapa antes e depois da atualização.

## Revisão de 20/12/2026

Aula 13. `LugarDuplicadoNaoReserva` distingue um corpo com duas escolhas do reenvio corrigido e inspeciona os eventos. A contraprova ativa [`AllowDuplicateProperties` do .NET 10](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0). A regra da API não inspeciona gravações externas em [`jsonb` do PostgreSQL 18](https://www.postgresql.org/docs/18/datatype-json.html).
