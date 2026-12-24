# 18. O retrato da memória

Dois plantões, a mesma reclamação. “A conferência ficou lenta.” Em um deles ninguém atende o caixa. No outro a memória cresce e não volta. Qual registro pedir primeiro?

Antes de abrir uma ferramenta, escolha uma hipótese que ela possa derrubar. Se o programa guarda tudo, espero encontrar muitos objetos da remessa ainda alcançáveis. Se faltam trabalhadores, espero encontrar uma razão comum para eles não voltarem ao conjunto. Se o banco demora, espero encontrar tempo gasto na passagem dos lotes para o destino, mesmo com trabalhadores livres.

## Deixe uma pista conhecida

Em `aulas/18.cs` crie uma classe pequena que guarda um vetor de 256 KiB. O modo defeituoso prende 128 instâncias a uma lista estática. Antes de executar, multiplique os dois números. O acréscimo esperado só em conteúdo é de 32 MiB. A classe e a lista também têm custo.

```csharp
static partial class Esteira
{
    sealed class Copia
    {
        public readonly byte[] Corpo = new byte[262144];
    }

    static readonly List<Copia> Historico = [];

    public static async Task Aula18(bool erro, string[] args)
    {
        long antes = GC.GetTotalMemory(true);
        for (int i = 0; i < 128; i++)
        {
            var pagina = new Copia();
            pagina.Corpo[0] = (byte)i;
            if (erro) Historico.Add(pagina);
        }
        long vivos = GC.GetTotalMemory(true) - antes;
        Console.WriteLine($"pid={Environment.ProcessId} cópias={Historico.Count} diferença={vivos}");
        if (args.Contains("plantao"))
        {
            for (int i = 0; i < 90; i++)
            {
                foreach (var linha in Gerar(5000, 511)) _ = Ler(linha);
                await Task.Delay(500);
            }
        }
        Exigir(vivos < 4 * 1024 * 1024 && Historico.Count == 0, "cópias vivas");
    }
}
```

`GC.GetTotalMemory(true)` pede uma estimativa do espaço gerenciado em uso, com oportunidade de coleta. A própria medição interfere no programa. Estamos criando um ensaio de laboratório, sem recomendar coletas forçadas no caminho de cada pedido. O limite de quatro MiB deixa folga para estruturas auxiliares e referências locais que ainda sobrevivam.

```bash
docker compose run --rm -T dev bash montar 18 aula
docker compose run --rm -T dev bash montar 18 erro

./m aula 18
./m erro 18
docker compose run --rm -T dev bash validar 18
```

No modo correto vimos uma diferença de 262.360 bytes. No defeito, 33.561.800. O tamanho sugere uma explicação. Ainda precisamos descobrir quais objetos ficaram e quem os segura.

## Entre na mesma bancada

Use `docker compose run --rm dev bash` ou `./m shell`. Os comandos desta seção rodam dentro do contêiner, com o mesmo usuário e a mesma pasta temporária do processo observado. A imagem instala [dotnet-counters](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-counters), [dotnet-trace](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-trace) e [dotnet-dump](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-dump). Cada uma preserva um tipo de evidência. A primeira acompanha medidas ao longo do tempo. A segunda registra acontecimentos e amostras de execução. A terceira guarda um retrato do processo.

Leia o arquivo `diagnostico` e execute o conjunto como script. Abaixo está o conteúdo completo. A segunda posição escolhe o capítulo. O argumento `plantao` mantém a atividade por cerca de 45 segundos. O script inicia o programa em segundo plano, captura seu identificador em `$!` e encerra só esse filho ao sair.

```bash
#!/usr/bin/env bash
set -euo pipefail
cd /livro
pasta=$(mktemp -d)
etapa=${2:-18}
DESTINO="$pasta" bash montar "$etapa" preparar
cd "$pasta"
dotnet bin/Release/net10.0/Esteira.dll "${1:-erro}" plantao > estado.txt 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true' EXIT
sleep 1
echo "pid=$pid"
dotnet-counters collect -p "$pid" --counters System.Runtime --format csv --duration 00:00:04 -o contadores
dotnet-trace collect -p "$pid" --profile dotnet-common,dotnet-sampled-thread-time --duration 00:00:03 -o carga.nettrace
dotnet-trace report carga.nettrace topN -n 8
dotnet-dump collect -p "$pid" --type Heap -o memoria
dotnet-dump analyze memoria -c 'dumpheap -stat -type Esteira+Copia' -c 'dumpheap -stat -type System.Byte[]' -c clrthreads -c exit
echo "Pasta de trabalho: $pasta"
```

```bash
bash diagnostico erro
```

No fim aparece o caminho da pasta temporária. Entre nela com `cd` seguido do caminho impresso. Como o script roda em outro Bash, você precisa fazer isso no terminal que continuou aberto. Inspecione o cabeçalho do CSV, os contadores e a pilha de objetos.

```bash
head -6 contadores.csv
grep 'dotnet.gc' contadores.csv | head
dotnet-dump analyze memoria -c 'dumpheap -type Esteira+Copia' -c exit
```

Compare o valor da coluna MT com a tabela de estatísticas no fim da saída. Identifique um endereço do tipo exato `Esteira+Copia`, excluindo o vetor e a lista. Em `dotnet-dump analyze memoria` digite `gcroot` seguido daquele endereço e depois `exit`. Procure o caminho da lista estática até o objeto. Em nosso retrato havia 128 instâncias, mas só 3.072 bytes na linha desse tipo. O que explica a diferença? Os vetores associados estão na linha de `System.Byte[]`. Juntos, os vetores desse tipo em todo o processo somaram 33.585.821 bytes. Volte com `cd /livro` e execute `bash diagnostico aula`. Na segunda fotografia vimos uma única instância e cerca de 290 mil bytes em vetores. A identidade dos endereços muda entre processos.

## Volte ao telefone do capítulo 5

Ainda no terminal do contêiner, volte com `cd /livro` e execute `bash validar 05`. Anote o pulso das três passagens. A sonda perde o prazo na do meio e volta a ser atendida na última.

Agora rode `bash diagnostico erro 05`. O plantão prolonga a espera do observador por 45 segundos depois de medir o prazo da sonda. O processo imprime o pulso só depois dessa pausa e o roteiro pode encerrá-lo antes disso. Use a passagem anterior para saber se a sonda respondeu. Nesta coleta, procure os trabalhadores ocupados. Entre com `cd` na pasta impressa e execute os comandos abaixo.

```bash
grep 'queue.length' contadores.csv
dotnet-dump analyze memoria -c threadpool -c 'clrstack -all' -c exit
```

Encontramos dois trabalhadores, zero livres e duas pilhas passando por `Task.SpinThenBlockingWait` e pelo mesmo ponto de `Aula05`. O observador em `Thread.Sleep` é um terceiro participante que prolonga a experiência. Na nossa versão da ferramenta a coluna de fila no CSV apareceu como `Rate` e registrou zero durante uma espera estável. Leia a unidade antes de interpretar esse zero como uma fila vazia. Compare a sonda da validação com as pilhas do diagnóstico. As duas observações vêm de execuções distintas. Compare com `bash diagnostico aula 05` após voltar a `/livro`.

Já o relatório `topN` do trace agrupa amostras de execução. Uma função que domina o tempo de CPU merece investigação. Uma espera longa pode quase desaparecer desse ranking. Amostras de CPU, tempo de parede e memória retida respondem a perguntas diferentes.

## Limites de uma fotografia

Os arquivos de diagnóstico podem conter dados dos usuários, chaves e trechos de documentos. Use só os dados sintéticos do laboratório. Saia com `exit` para descartar a pasta temporária. Se o ambiente recusar a coleta, verifique o usuário, o espaço disponível e as [condições de diagnóstico em contêineres](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/diagnostics-in-containers). Preserve as proteções do computador. Coletar um dump também pode pausar o processo e consumir memória extra.

**Decisão de plantão.** Um relatório mostra uso alto de CPU e nenhuma cópia retida. A equipe quer aumentar o número de trabalhadores. Que prova falta?

**Comentário.** Descubra primeiro se os trabalhadores estão calculando ou presos. Use amostras de CPU para localizar o cálculo e pilhas para localizar bloqueios. Aumentar a concorrência de uma CPU já saturada pode aumentar a disputa. Agora vamos medir o que acontece a quem tenta usar o serviço enquanto a importação trabalha.

---

[Dois pedidos para a mesma feira](17%20-%20Dois%20pedidos%20para%20a%20mesma%20feira.md) · [Sumário](Sum%C3%A1rio.md) · [A demora que a média esconde](19%20-%20A%20demora%20que%20a%20m%C3%A9dia%20esconde.md)
