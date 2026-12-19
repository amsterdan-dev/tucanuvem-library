# 9. O pedaço que sobrou

Oito caixas de 128 fichas ficam prontas. Sobre a mesa sobra uma ficha. O encarregado conta oito caixas, distribui uma tarefa por caixa e anuncia que o turno terminou. Quem conferiu a posição 1.025?

## Escolha a unidade de trabalho

As comparações de preço e saldo de uma oferta independem das demais. Podemos entregar intervalos diferentes a trabalhadores diferentes. Se dois cálculos usam processadores ao mesmo tempo, há paralelismo. Já duas consultas de preço podem permanecer em andamento durante a mesma janela de tempo mesmo em uma única CPU. Essa sobreposição é concorrência.

Criar uma tarefa por comparação traria um custo de organização alto para pouquíssimo cálculo. Em `aulas/09.cs`, agrupe 128 posições em cada parte. Faça um vetor de respostas com o tamanho do lote. A resposta da entrada de índice 127 precisa cair na saída de índice 127, independentemente de qual parte acabe primeiro.

| Tamanho | Divisão inteira por 128 | Partes necessárias |
| ---: | ---: | ---: |
| 0 | 0 | 0 |
| 128 | 1 | 1 |
| 1.025 | 8 | 9 |

Antes de copiar a fórmula, encontre os limites da parte de índice 8. Ela começa em `8 × 128`, ou 1.024. O limite superior deve ser o menor entre 1.152 e o tamanho real do vetor. A comparação estrita `i < fim` inclui um único elemento. A posição de negócio começa em um, o índice do vetor começa em zero.

```csharp
static partial class Esteira
{
    static async Task<bool[]> Conferir(Oferta[] lote, CancellationToken token,
                                        bool truncar = false)
    {
        const int bloco = 128;
        var classificadas = new bool[lote.Length];
        int partes = (lote.Length + (truncar ? 0 : bloco - 1)) / bloco;
        var opcoes = new ParallelOptions { MaxDegreeOfParallelism = 2, CancellationToken = token };
        await Parallel.ForEachAsync(Enumerable.Range(0, partes), opcoes, (parte, parar) =>
        {
            parar.ThrowIfCancellationRequested();
            int fim = Math.Min((parte + 1) * bloco, lote.Length);
            for (int i = parte * bloco; i < fim; i++) classificadas[i] = lote[i].Valida;
            return ValueTask.CompletedTask;
        });
        return classificadas;
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        foreach (int n in new[] { 0, 128, 1025 })
        {
            var ofertas = Gerar(n).Select(l => Ler(l)).ToArray();
            var estados = await Conferir(ofertas, default, erro);
            Console.WriteLine($"linhas={n} aceitas={estados.Count(x => x)}");
            Exigir(estados.SequenceEqual(ofertas.Select(x => x.Valida)), "cauda perdida");
        }
    }
}
```

## O que ficou protegido pela divisão

Somar 127 antes da divisão inteira arredonda para cima neste domínio de lotes pequenos. Para valores perto de `int.MaxValue` teríamos de cuidar do estouro. Cada parte lê o mesmo vetor imutável durante o cálculo e escreve em índices exclusivos. Quem chama só recebe a saída depois de aguardar todas as partes. Com esses três cuidados, nenhum leitor surpreende um colega no meio da escrita.

`MaxDegreeOfParallelism` limita a duas as operações concorrentes, compatível com o orçamento do laboratório. O runtime pode executar menos. O corpo termina com `ValueTask.CompletedTask` porque o cálculo termina ali. A interface assíncrona nos permite compor a etapa com o restante do trabalho.

```bash
docker compose run --rm -T dev bash montar 09 aula
docker compose run --rm -T dev bash montar 09 erro

./m aula 09
./m erro 09
docker compose run --rm -T dev bash validar 09
```

O lote de 1.025 tem uma rejeição prevista, na posição 997. Por isso esperamos 1.024 aceitações. A versão truncada marca 1.023. O último espaço conserva o valor inicial `false`. Se a última oferta fosse inválida, o teste poderia passar por coincidência. Compare sempre com o caminho serial e escolha ao menos uma cauda cujo resultado difira do valor inicial.

## A conta do fotógrafo

Vale usar a mesma divisão para gerar miniaturas quando uma foto leva um segundo e a seguinte leva um minuto?

**Comentário.** Distribuir quantidades iguais pode concentrar todo o custo em um intervalo. Tente blocos menores e compare tempo e consumo com uma passagem simples. Na feira as comparações são tão baratas que o cálculo serial pode vencer. Os [riscos de paralelização](https://learn.microsoft.com/en-us/dotnet/standard/parallel-programming/potential-pitfalls-in-data-and-task-parallelism) incluem coordenação e acesso à memória. A próxima proposta elimina o vetor e pede aos trabalhadores que escrevam no mesmo total. Aí perdemos a proteção mais importante deste desenho.

---

[O pedido de parar](08%20-%20O%20pedido%20de%20parar.md) · [Sumário](Sum%C3%A1rio.md) · [Dois fiscais e um único total](10%20-%20Dois%20fiscais%20e%20um%20%C3%BAnico%20total.md)
