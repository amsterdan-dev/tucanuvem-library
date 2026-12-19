# 1. O computador que o programa enxerga

Davi tem de testar combinações de livros para várias escolas. Para terminar mais cedo, quer repartir o cálculo. Pense em duas perguntas diferentes. Quantos pedaços ele pode preparar? Quanto trabalho o computador consegue fazer ao mesmo tempo?

A máquina da equipe anuncia doze processadores lógicos. Davi divide um lote em doze pedaços, põe o Radar num contêiner e promete que a fila de escolas vai andar doze vezes mais rápido. Logo na abertura, a monitoração mostra uma cota de uma CPU e meia. Quantos pedaços podem progredir? O que o programa vai imprimir se perguntarmos quantos processadores existem?

Escreva dois números antes de começar. Um para a resposta do .NET. Outro para o máximo de **tempo de CPU** que o processo poderia consumir em cem milissegundos, se esse fosse o período da cota. No fim da aula, explique por que as perguntas têm unidades diferentes.

## De uma instrução ao painel

Para comparar dois preços, o computador precisa buscar dados, executar instruções e produzir um resultado. Cada núcleo físico dispõe de recursos de execução e de memória próxima, os caches. Consultar dados já presentes num cache costuma custar menos do que buscá-los na memória principal. Num processador com múltiplos contextos de hardware por núcleo, o sistema operacional pode enxergar mais de um processador lógico por núcleo. Esses contextos compartilham recursos. Contar endereços onde agendar trabalho não mede quantas comparações cabem por segundo.

Um **processo** contém o espaço de endereçamento e recursos do programa. Uma **thread** é um fluxo de execução com seu próprio estado de execução e sua pilha. Duas threads do mesmo processo podem alcançar o mesmo objeto. Isso tornará possível dividir um cálculo e também perder uma atualização.

O escalonador do sistema operacional decide qual thread pronta vai executar em cada processador lógico disponível. Quando uma thread espera uma entrada, pode deixar de ser candidata. Mesmo uma thread pronta pode ter de aguardar sua vez. Desenhe o avanço de dois atendimentos, A e B. Cada coluna representa o mesmo intervalo.

```text
tempo                  1 2 3 4
um processador lógico  A B A B

dois disponíveis   1   A A . .
                   2   B B . .
```

Nos dois desenhos, os atendimentos estão em andamento durante uma parte comum do tempo. Isso é **concorrência**. No segundo, duas sequências de instruções executam ao mesmo tempo. Esse é o sentido de **paralelismo** que usaremos. O desenho ignora trocas de contexto, dependências e custos de memória. Ele diz que o segundo arranjo é possível. Para falar de ganho precisamos medir.

## Comece pelo limite do laboratório

Em um Bash comum, sem privilégios de administrador, confira se `docker version` mostra cliente e servidor. O Compose organiza a configuração que repetiremos. Crie uma pasta e mantenha nela os terminais da máquina.

```bash
# Máquina A
docker version
docker compose version
mkdir radar
cd radar
```

**Arquivo `compose.yaml`**

```yaml
name: radar
services:
  dev:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    init: true
    network_mode: none
    cpus: "${RADAR_CPUS:-2}"
    user: "${DEV_UID:-1000}:${DEV_GID:-1000}"
    working_dir: /work
    volumes:
      - .:/work
    environment:
      HOME: /tmp
      DOTNET_CLI_TELEMETRY_OPTOUT: "1"
      DOTNET_NOLOGO: "1"
      DOTNET_USE_POLLING_FILE_WATCHER: "1"
      NUGET_PACKAGES: /work/.cache/nuget
```

O serviço `dev` usa o [SDK .NET 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). A imagem traz compilador, CLI e ASP.NET Core. O Docker baixa a imagem antes de iniciar o programa. `network_mode: none` deixa apenas a interface interna de loopback. Mais adiante cliente e servidor conversarão dentro deste contêiner. Nenhuma porta da máquina precisa ser liberada.

O ponto em `.:/work` monta a pasta atual. O editor altera os mesmos arquivos que o compilador lê em `/work`. O processo usa o usuário e o grupo do terminal para que você consiga editar também o que ele criar. `init` ajuda a encaminhar sinais e recolher processos encerrados. `HOME` é temporário. O cache de pacotes fica na montagem. Desligamos telemetria e a mensagem de abertura da CLI e pedimos ao observador que verifique mudanças nos arquivos periodicamente.

O campo `cpus` aceita uma variável. Na ausência de valor, escolhemos duas unidades de capacidade. Se o motor ou a máquina virtual permitir só uma, comece com `export RADAR_CPUS=1`. Você poderá concluir o estudo nessa condição. Registre a limitação nas comparações. Se o Docker avisar que a cota não foi aplicada, investigue o suporte aos [limites de CPU](https://docs.docker.com/engine/containers/resource_constraints/#cpu) antes de interpretar o resultado.

**Arquivo `.gitignore`**

```text
bin/
obj/
.cache/
etapas/
.env
core
core.*
```

Se usar Git, esses nomes deixam saídas de compilação, configurações locais e ensaios fora do versionamento. O Docker continuará enxergando os arquivos da pasta montada.

```bash
# Máquina A
export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
docker compose config -q
docker compose run --rm -T dev dotnet --version
```

`id` informa os identificadores do usuário e do grupo. `export` os entrega ao Compose. Repita a linha ao iniciar outro terminal para os comandos extensos. `config -q` valida a configuração em silêncio. `run` cria uma instância só para o comando. `--rm` descarta o contêiner no fim e `-T` dispensa o terminal interativo. Daqui em diante, a parte depois de `dev` é o programa executado lá dentro. Espere `10.0.405` e saída zero. A primeira execução pode levar um tempo para baixar a imagem. Na versão testada, a CLI também pôde avisar que teve dificuldade ao verificar workloads opcionais. O projeto usa o que já vem no SDK. Confira a saída do build e o código de retorno antes de decidir se algo impede o exercício.

## Pergunte ao próprio programa

**Arquivo `Radar/Radar.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <ServerGarbageCollection>false</ServerGarbageCollection>
  </PropertyGroup>
</Project>
```

O SDK Web permite usar o servidor Kestrel quando chegarmos às livrarias. Por enquanto o programa termina após imprimir o diagnóstico. `net10.0` fixa o alvo, `ImplicitUsings` importa namespaces comuns e `Nullable` ativa a análise das referências que podem ser nulas. Mantemos o coletor de lixo em modo de estação de trabalho para o pequeno processo do laboratório. Mudar o coletor junto com a cota complicaria a interpretação de comparações futuras.

**Arquivo `Radar/Ambiente.cs`**

```csharp
static class Ambiente
{
    public static int Inspecionar(string? esperado)
    {
        int visiveis = Environment.ProcessorCount;
        Console.WriteLine($"processo={Environment.ProcessId} thread={Environment.CurrentManagedThreadId}");
        Console.WriteLine($"processadores={visiveis} runtime={Environment.Version}");
        const string arquivo = "/sys/fs/cgroup/cpu.max";
        Console.WriteLine("cpu.max=" + (File.Exists(arquivo)
            ? File.ReadAllText(arquivo).Trim() : "indisponível"));

        if (esperado == null) return 0;
        if (!int.TryParse(esperado, out int n) || n < 1) return 2;
        if (visiveis == n) return 0;
        Console.Error.WriteLine($"Esperava {n}, encontrei {visiveis}");
        return 10;
    }
}
```

O identificador da thread é gerenciado pelo .NET. Não o use como número do núcleo. O processo pode migrar entre processadores enquanto roda e um identificador pode reaparecer em outra execução. A leitura de `cpu.max` é uma pista complementar disponível em sistemas com cgroup v2. Se o arquivo estiver ausente, preservamos essa falta de informação.

**Arquivo `Radar/Program.cs`**

```csharp
if (args is ["ambiente"] or ["ambiente", _])
    return Ambiente.Inspecionar(args.ElementAtOrDefault(1));

Console.Error.WriteLine("Uso: ambiente [esperado]");
return 2;
```

O padrão de lista aceita um comando com ou sem um valor esperado. O segundo argumento ausente chega como `null`. O retorno do programa é um contrato com quem chama. Zero significa que a verificação passou, 2 indica uso incorreto e 10 indica que um número válido divergiu do observado.

```bash
# Máquina A
docker compose run --rm -T dev dotnet build Radar -c Release -warnaserror
docker compose run --rm -T dev dotnet run --project Radar -c Release -- ambiente
```

`build` compila a pasta que contém o projeto. Usamos a configuração otimizada `Release` e pedimos que os avisos de compilação contem como erros. `run` também compila se necessário e executa. O separador `--` entrega o restante ao Radar. Na bancada da feira, a contagem foi 2 e o arquivo mostrou `200000 100000`.

## Uma previsão errada de propósito

Rode uma linha por vez no Bash interativo. A atribuição antes do comando dura só aquela execução. Inspecione `$?` imediatamente, pois o próximo comando também produz um código de saída.

```bash
# Máquina A
RADAR_CPUS=1 docker compose run --rm -T dev dotnet run --project Radar -c Release -- ambiente 2
echo "$?"
RADAR_CPUS=1 docker compose run --rm -T dev dotnet run --project Radar -c Release -- ambiente 1
echo "$?"
```

No Linux com a cota ativa, procure `Esperava 2, encontrei 1` e retorno 10. A segunda execução preserva o ambiente e corrige a hipótese. Exija 0. Se o contêiner sequer iniciou, ainda falta produzir o erro de diagnóstico.

Leia os valores de [cpu.max](https://www.kernel.org/doc/html/latest/admin-guide/cgroup-v2.html) em microssegundos. O primeiro é o orçamento agregado e o segundo é o período. `max` no primeiro campo significa ausência de limite naquele nível. Outros limites podem atuar acima dele.

| Cota pedida | Exemplo de cpu.max | Tempo agregado por período | Contagem observada |
| --- | --- | --- | --- |
| 1 | `100000 100000` | 100 ms | 1 |
| 1,5 | `150000 100000` | 150 ms | 2 |
| 2 | `200000 100000` | 200 ms | 2 |

Os números da tabela vieram de uma máquina com pelo menos dois processadores disponíveis. Em um período de 100 ms, duas threads executando simultaneamente por 75 ms cada podem esgotar 150 ms de orçamento. Nesse modelo simples, o grupo aguarda a renovação para voltar a consumir CPU. Uma única thread não executaria 150 ms de instruções em 100 ms. O limite também não reserva capacidade exclusiva.

O [.NET no Linux](https://learn.microsoft.com/en-us/dotnet/api/system.environment.processorcount?view=net-10.0) considera processadores lógicos, afinidade e limite de utilização arredondado para cima. Vale a menor restrição aplicável. O valor é fixado na inicialização do runtime. Duas cotas diferentes podem produzir o mesmo inteiro. É por isso que criamos um processo por observação e anotamos as duas informações.

## Construa o atalho depois de entender a chamada

Primeiro experimente uma sessão livre. Sem `-T`, o Compose liga o terminal ao Bash do contêiner.

```bash
# Máquina A
docker compose run --rm dev bash
```

```bash
# dev
pwd
dotnet watch --project Radar --no-hot-reload run -- ambiente
```

Confira `/work`. Espere o programa terminar e o [observador](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-watch) informar que aguarda mudanças. Pelo editor, troque o texto `processadores=` por `visíveis=` e salve. O modo `--no-hot-reload` pede uma nova execução em vez de aplicar uma correção em memória. Confira o rótulo, restaure o original e aguarde a nova saída. Para depurar a previsão, imprima também `esperado` antes da comparação e observe por que ele pode ser nulo. Retire a linha temporária. Use Ctrl+C para parar a observação.

```bash
# dev
exit
```

```bash
# Máquina A
docker compose down
```

`down` encerra os recursos do projeto Compose. Pode avisar que não há nada para remover, pois usamos instâncias descartáveis. A montagem preserva os fontes e as pastas geradas. Para recomeçar sem binários, pare o observador e remova pelo editor somente `Radar/bin`, `Radar/obj` e `.cache` desta cópia. A próxima compilação os recria.

**Arquivo `m`**

```bash
#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")"
export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
acao=${1:-help}
if (( $# )); then shift; fi
dev() { exec docker compose run --rm -T dev "$@"; }
radar() { dev dotnet run --project Radar -c Release -- "$@"; }

case "$acao" in
  help) echo "ambiente | dotnet | shell | down" ;;
  ambiente) radar ambiente "$@" ;;
  dotnet) dev dotnet "$@" ;;
  shell) exec docker compose run --rm dev bash "$@" ;;
  down) exec docker compose down "$@" ;;
  *) echo "Comando desconhecido. Use ./m help" >&2; exit 2 ;;
esac
```

O script muda para a própria pasta, carrega os IDs e retira apenas o nome da ação com `shift`. `"$@"` conserva os argumentos separados, mesmo com espaços. `exec` entrega o processo e o código de saída ao comando real. `set -e` interrompe o script em caso de falha e `-u` chama atenção para variáveis ausentes. Criamos uma função para executar qualquer comando no serviço e outra para o nosso projeto. A CLI do SDK continua disponível inteira.

```bash
# Máquina A
chmod +x m
./m help
./m dotnet --version
RADAR_CPUS=1 ./m ambiente 1
./m ambiente "duas CPUs"
echo "$?"
```

`chmod +x` concede permissão de execução. O último argumento é uma única cadeia inválida. Espere 2. Se o motor suportar a cota fracionária, compare agora `RADAR_CPUS=1.5 ./m ambiente` com o resultado da tabela. Para abrir o mesmo Bash livre, use `./m shell`. Para encerrar, `./m down`. Não é preciso manter uma instância ligada entre capítulos.

## O que diria a Davi?

1. Imagine duas réplicas, cada uma com cota de 0,75. A soma promete o mesmo comportamento de uma com 1,5? Pense em um único pedido indivisível.
2. Um relatório leva oito segundos, embora o processo indique dois processadores. Que outra medida pediria antes de aumentar a máquina?

### Depois da tentativa

Uma réplica com 0,75 pode ver um processador. Um único pedido preso a ela só dispõe do orçamento daquele grupo. A outra réplica pode atender outra pessoa, mas não empresta automaticamente a própria cota. Mesmo na réplica maior, um caminho de execução estritamente sequencial continuará com limites.

A promessa dos doze pedaços ficou sem fundamento. Ainda falta descobrir se o trabalho usa o processador durante a espera de quem fez o pedido. Compare tempo decorrido com o tempo que o sistema cobrou do processo. Essa diferença é o primeiro instrumento que vamos acrescentar ao Radar.

[Voltar ao sumário](Sum%C3%A1rio.md)
