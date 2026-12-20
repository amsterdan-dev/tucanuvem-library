# 32. O painel que parece rápido

A chefia tolera uma resposta lenta em cada vinte consultas. A equipe mostra uma média de 78 milissegundos. Com isso é possível saber se a meta foi atendida?

Uma média esconde a distribuição. Definimos uma medida concreta para o exercício. Ordene vinte durações e escolha a de posição 19 contando a partir de 1. Essa convenção de posto superior para o percentil 95 exige que ao menos dezenove fiquem no limite de 150 milissegundos. Registre a convenção, a janela e o tamanho da amostra.

Há dois experimentos. Primeiro cronometre vinte consultas reais em sequência. O maior valor pode incluir o trabalho da primeira chamada. Depois aplique a regra a uma amostra controlada. Assim uma máquina lenta não quebra o teste do cálculo e a amostra conhecida não se passa por resultado de desempenho do servidor.

### Arquivo `aulas/32Orcamento.cs`

```csharp
public sealed class Orcamento() : Etapa(32, "dentro", "fora")
{
    public static int Percentil95(int[] tempos) =>
        tempos.Order().ElementAt((int)Math.Ceiling(tempos.Length*0.95)-1);

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var tempos = new List<double>();
        for (var i=0;i<20;i++)
        {
            var inicio = Stopwatch.GetTimestamp();
            var texto = await mesa.Http.GetStringAsync("/agenda/0");
            Mesa.Exigir(texto is "livre" or "ocupada","contrato");
            tempos.Add(Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);
        }
        tempos.Sort();
        Console.WriteLine($"painel p95={tempos[18]:F3} ms, máximo={tempos[19]:F3} ms");
        var atuacao = Enumerable.Repeat(40,20).ToArray();
        atuacao[19]=800;
        if (risco) atuacao[18]=800;
        return Percentil95(atuacao) <= 150 ? "dentro" : "fora";
    }
}
```

## Na bancada

Dezenove chamadas de 40 e uma de 800 somam 1560 ms. A média é 78 e a posição 19 ainda é 40. Troque mais uma por 800. A média continua abaixo da meta, mas a posição 19 sobe a 800. Observe também os números impressos pela máquina, que variam entre rodadas.

```bash
docker compose run --rm -T dev bash montar aula 32
docker compose run --rm -T dev bash montar erro 32
docker compose run --rm -T dev bash montar aula 32
```

```text
32 OK | dentro | alvo dentro
32 DIVERGIU | fora | alvo dentro
32 OK | dentro | alvo dentro
```

Com o atalho, rode `./m aula 32`, depois `./m erro 32` (saída 42) e novamente `./m aula 32`.

## Agora é com você

O painel atende cem caminhões ao mesmo tempo? Que experiência falta antes de dizer sim?

## Uma forma de conferir

Varie chegadas concorrentes, aqueça o sistema, registre falhas e filas de conexão e repita janelas com dados representativos. Inclua a rede real e separe o cliente de carga do servidor. As vinte chamadas locais medem uma trajetória sequencial sem esses elementos.

[O que preservar num registro de decisão](https://learn.microsoft.com/pt-br/azure/well-architected/architect-role/architecture-decision-record)

---

[Costurar duas pontas de uma investigação](31%20-%20Costurar%20duas%20pontas%20de%20uma%20investiga%C3%A7%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [Uma coluna atravessa duas versões](33%20-%20Uma%20coluna%20atravessa%20duas%20vers%C3%B5es.md)
