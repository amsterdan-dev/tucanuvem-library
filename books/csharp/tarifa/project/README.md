# Tarifa · TDD e refatoração em C#

Projeto de referência dos [12 capítulos em português](../pt-br/Sum%C3%A1rio.md). O conteúdo desta pasta corresponde ao fim do livro. Para praticar TDD, comece com uma pasta vazia seguindo o capítulo 1 ou recupere uma das etapas abaixo. Os arquivos do projeto e os roteiros editoriais ficam no acervo. O leitor recebe os blocos que ensinam a construir a aplicação.

O Tarifa simula o preço de saída de um estacionamento. `Meter` calcula a tarifa, `Desk` observa o relógio, `Amount` aplica a cortesia e `Receipt` leva os centavos e a linha da impressora à guarita. A API recebe `POST /saidas` com uma entrada e, opcionalmente, um vale. O operador usa apenas dados fictícios.

## Bancada

Use um editor, terminal Bash e Docker com Compose para containers Linux. O primeiro uso baixa imagens e dependências. Na pasta `project/`, escolha um nome e uma porta próprios se houver outra cópia. Por padrão o Compose usa `tarifa` e publica em `127.0.0.1:5540`. Se a permissão de execução de `m` tiver sido perdida, use `chmod +x m`.

```bash
# Máquina
export COMPOSE_PROJECT_NAME=tarifa-estudo
export TARIFA_PORT=5540
./m help
./m up
./m dotnet --version
./m dotnet restore Tarifa.slnx
./m build -warnaserror
./m test --no-build --minimum-expected-tests 69
./m only VoucherTests
./m watch
```

Use as mesmas variáveis nos dois terminais. O script cria `.env` com UID e GID quando necessário. O terminal A fica com o servidor em execução. Para observar a API, abra outra sessão no mesmo projeto.

```bash
# Máquina B
export COMPOSE_PROJECT_NAME=tarifa-estudo
export TARIFA_PORT=5540
docker compose exec dev bash
```

```bash
# dev
set -o pipefail
curl -fsS http://localhost:5540/pronto | jq .
entry=$(date -u -d "3 minutes ago" +%FT%TZ)
curl -fsS -H "Content-Type: application/json" -d "{\"entry\":\"$entry\",\"voucher\":true}" http://localhost:5540/saidas | jq .
exit
```

Confira o serviço `tarifa`, zero centavos e a linha `"L|ISENTO "` com um espaço no fim. Encerre o acompanhamento no terminal A com Ctrl+C. Para parar use `./m down`. Para retomar, mantenha o nome do projeto e execute `./m up`. O volume `perfil` guarda o cache do SDK. Se quiser apagá-lo, confira o nome do projeto e rode `docker compose down --volumes` nessa pasta.

| Fora do container | Atalho | Resultado |
| --- | --- | --- |
| `docker compose exec dev bash` | `./m shell` | Terminal em `/work` para usar a CLI diretamente |
| `docker compose exec dev dotnet new console --dry-run -o "pasta de teste"` | `./m dotnet new console --dry-run -o "pasta de teste"` | Argumentos com espaços preservados |
| `docker compose exec dev dotnet build tests/Checks -warnaserror` | `./m build -warnaserror` | Compila a API, a biblioteca e a suíte |
| `docker compose exec dev dotnet test --project tests/Checks` | `./m test` | Todos os exemplos |
| `docker compose exec dev dotnet test --project tests/Checks --filter-class DeskTests --minimum-expected-tests 1` | `./m only DeskTests` | Ao menos um exemplo descoberto |

Use `./m only Ausente` para experimentar uma seleção vazia e confira o código com `echo $?`. Investigue a primeira asserção divergente em uma classe. Para ver os pacotes use `./m dotnet list tests/Checks package --vulnerable --include-transitive`.

## Recuperar uma etapa

Mantenha o diretório `../pt-br` junto ao projeto. Escolha um código da tabela. Com a bancada configurada, execute na raiz deste projeto.

```bash
# Máquina
docker compose run --rm --no-deps -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 04r
cd etapas/04r
export COMPOSE_PROJECT_NAME=tarifa-quatro
export TARIFA_PORT=5541
./m up
./m only MeterTests
```

Espere uma falha em `SegundaFracaoExtra`, com expectativa de 1.100 e resultado 850. Ao concluir, rode `./m down` na cópia antes de fechar o terminal. A extração recusa uma pasta de destino existente. Guarde o trabalho que quiser manter fora de `etapas/`. O reconstrutor inclui o atalho do capítulo 1 desde a primeira etapa para facilitar a execução independente.

| Capítulo | Sequência executável | Casos no fim | O que observar |
| --- | --- | ---: | --- |
| 1 | 01r → 01g | 1 | Aos dez minutos a cobrança antiga falha |
| 2 | 02r → 02g → 02f | 2 | Um tick a mais precisa custar seis reais |
| 3 | 03r → 03g → 03f | 7 | O 41º minuto muda de faixa |
| 4 | 04r → 04g → 04b → 04h → 04f | 11 | Duas fronteiras derrubam a cadeia de condições |
| 5 | 05r → 05g → 05b → 05f | 14 | Duração negativa e perda dos centavos |
| 6 | 06r → 06g → 06f | 18 | A quinta fração extra revela o teto |
| 7 | 07r → 07g → 07b → 07h → 07e → 07f | 27 | Duas datas e limite de 31 dias |
| 8 | 08r → 08g | 28 | Uma virada sem esperar a madrugada |
| 9 | 09r → 09g → 09b → 09h → 09f | 32 | Rota ausente e três recusas |
| 10 | 10x ↩ 09f → 10r → 10g → 10b → 10h → 10f | 39 | A mesma cortesia começa pelo HTTP ou pelo total |
| 11 | 11c → 11r → 11g → 11f | 44 | O visor preserva o formato da impressora |
| 12 | 12r → 12g → 12b → 12h → 12n → 12f → 12t → 12u → 12i → 12j → 12k → 12l → 12p | 69 | Desafio, controle de integração e imagem Release |

Para tentar o desafio sem ver a solução, recupere `11f` e use o enunciado no fim do capítulo 11. Guarde a solução fora do projeto antes de voltar à montagem guiada. Os sufixos `r` e `b` marcam a primeira e a segunda falha planejada. `10x` é uma falha alternativa sobre `09f`. No capítulo 12, também são vermelhas as etapas `12t`, `12i` e `12k`.

## Reconstruir e testar o livro

Execute em `project/`. A rotina monta o texto e o projeto somente para leitura e usa uma área de trabalho descartável, sem acesso ao socket Docker. Reserve alguns minutos e espaço para 56 compilações.

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="tarifa-editorial-${id:?}"
  trap 'docker compose down --volumes --rmi local' EXIT
  docker compose run --rm --build --no-deps -T \
    -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh
)
```

`scripts/etapas.py` lê os marcadores de arquivos, substituições e etapas. A lista de destinos é fechada. A verificação recusa trechos ambíguos e compara os 26 arquivos finais com a referência. Os comandos de terminal e as sondagens temporárias dos capítulos 7 e 11 ficam fora da reconstrução. `scripts/validar.sh` compila cada estado com avisos tratados como erros e exige o total exato sem casos ignorados. Nas 22 etapas vermelhas exige código 2, quantidade de falhas, método e sinal esperado no relatório. As demais 34 devem sair com zero.

## Verificar os exercícios

Depois de tentar os exercícios, rode a conferência em outro ambiente descartável. Resolva também o desafio final antes de abrir o roteiro, pois ele contém soluções.

```bash
# Máquina em project/
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="tarifa-exercicios-${id:?}"
  trap 'docker compose down --volumes --rmi local' EXIT
  docker compose run --rm --build --no-deps -T \
    -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/exercicios.sh
)
```

O roteiro altera somente arquivos temporários reconstruídos pelo mesmo leitor das etapas. Antes de limitar o total a 31 tetos, ele repõe o cálculo de `12p` e confere os 17 casos de fronteira de `EdgeTests`. Por exemplo, troca o limite inclusivo por exclusivo, perde a fração na conversão para minutos, desloca o relógio, completa o caminho A da cortesia e retira um único espaço da impressão. Confira também os controles verdes. O exemplo de cinco minutos passa tanto na versão correta quanto na defeituosa do balcão. Esse resultado explica por que o livro escolheu quinze minutos.

## Imagem e rede

Com a bancada ligada ou parada, use `./m wire`. O comando completo está no capítulo 12. O cliente verifica a prontidão do processo, a resposta 200 nos pedidos válidos, o recibo gratuito, a faixa de resultados possíveis para 36 horas com vale e o problema HTTP 400. A prova termina com “Imagem verificada pela rede.” e código zero. A rede interna e as imagens locais desse ensaio são removidas ao sair. Se uma interrupção externa impedir a limpeza, identifique o prefixo exato em `docker compose ls` antes de retirar os recursos do ensaio.

## Limites

A guarita usa deslocamento fixo UTC−03, tolerância de dez minutos por entrada e teto por data. Para recibos datados use `Meter.Between`. As funções por duração dos primeiros capítulos tratam um único dia. Os valores de `Amount` no fluxo são centavos não negativos. O simulador confia no campo do vale e não verifica emissão nem consumo. Não há persistência, cancelas físicas, impressora real, autorização ou cobrança bancária. O relógio simulado está nos testes. O processo Release usa o relógio do sistema.

A bancada foi preparada para Linux amd64 com Docker 29.10.2, Compose 5.8.1, SDK 10.0.405, runtime ASP.NET Core 10.0.16, xUnit v3 4.0.4 e Microsoft.Extensions.TimeProvider.Testing 10.11.1. As imagens de base e os pacotes da distribuição podem receber atualizações.

## Provas realizadas em 17 de dezembro de 2026

- Construímos a aplicação incrementalmente e comparamos os arquivos de cada uma das 48 etapas com a extração do Markdown. Todas coincidiram. A reconstrução independente compilou sem avisos, confirmou 19 etapas com as falhas planejadas e 29 com todos os testes passando.
- A referência em uma cópia limpa passou nos 50 casos, inclusive depois de parar e retomar a bancada. A extração de `04r` preservou o caso vermelho e recusou a tentativa de sobrescrever a mesma pasta. A consulta do NuGet não indicou pacotes vulneráveis nas fontes consultadas, incluindo dependências transitivas.
- Exercitamos argumentos com espaços, saída 8 para filtro vazio, rejeição de opções, entrada no shell e recarga após editar e restaurar a resposta de prontidão. Tanto a sequência completa de comandos de rede quanto `./m wire` verificaram o processo Release.
- A conferência dos exercícios reproduziu o defeito de um tick, os controles que escondem erros e o caminho que começa pelo HTTP. A perda do espaço final apareceu tanto no teste do formato quanto no resultado do cliente.
- No leitor local com Node 26 e acesso ao R2 desativado, os 14 testes passaram. O Chromium em 360 px confirmou a busca, a navegação, 24 links internos e os 199 blocos iguais ao Markdown. A cópia do primeiro bloco foi conferida em cada um dos 12 capítulos. O sumário sem sessão exigiu login.

## Duração e datas cobradas

Os 52 exemplos de `12f` chegam a 63 em `12j` e a 69 em `12l` e `12p`. Eles incluem a fronteira da diária, entradas sem deslocamento, precisão de um tick na API inclusive ao recusar uma entrada futura e duas permanências de 36 horas com preços diferentes. A [última aula](../pt-br/12%20-%20A%20%C3%BAltima%20mudan%C3%A7a%20do%20turno.md) confere as duas pontas de uma permanência máxima. O exercício limita artificialmente o total a 31 tetos e pede que a prova da meia-noite passe e a do meio-dia falhe. No ensaio de rede, um prefixo de impressão correto não basta para aprovar a quantia. [Fonte do desenho](diagramas/datas.mmd).

### Revisão de 20/12/2026 · formato do bilhete

Uma prova mínima no SDK 10.0.405 em Docker confirmou que o formato da etapa 12j aceita `.+00:00` após os segundos, `+0000` e `+0:00`. O capítulo 12 agora pede três falhas HTTP em `12k` e aplica em `12l` uma [expressão gerada na compilação](https://learn.microsoft.com/en-us/dotnet/standard/base-types/regular-expression-source-generators). A validação do formato é local ao acordo com o equipamento. A conversão continua conferindo a validade da data.
