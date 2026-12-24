# 4. Oito empates cabem numa página?

A organização promete mostrar os três primeiros no telão da entrada. Sol tem 21 pontos. Oito equipes dividem a pontuação seguinte, 20. Lua tem 10. Se aparecerem três nomes, seis equipes com o mesmo mérito ficarão fora.

Antes de programar, escolha qual produto está sendo vendido. Uma página de três linhas pode separar o empate desde que indique como continuar. Uma divulgação que promete incluir todos os classificados até o corte precisa trazer também quem empatou na última linha.

## Descubra o valor da borda

Escreva os dez resultados em ordem. A terceira linha tem 20 pontos. No conjunto do Redis, isso corresponde ao valor -20. Inclua todos os valores menores ou iguais a -20. Para calcular o lugar atribuído a essa faixa, conte apenas os valores estritamente menores. Existe um, a equipe Sol. Logo todas as oito equipes têm o lugar 2.

Em `aulas/04.cs` combine a [consulta por índice e por pontuação](https://redis.io/docs/latest/commands/zrange/) com a [contagem em intervalo](https://redis.io/docs/latest/commands/zcount/). O último índice de uma faixa é inclusivo. Por isso o início tem índices de 0 a 2. `Exclude.Stop` retira o próprio empate da contagem de equipes melhores.

```csharp
using StackExchange.Redis;

static partial class Placar
{
    public static async Task Aula04(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        const string chave = "{areia}:pontos";
        var oito = Enumerable.Range(1, 8).Select(i => new Linha($"t{i}", 20, 2));
        await Montar(db, chave, oito.Append(new("sol", 21, 1)).Append(new("lua", 10, 10)));
        var topo = await db.SortedSetRangeByRankWithScoresAsync(chave, 0, 0);
        var primeiros = await db.SortedSetRangeByScoreAsync(chave, double.NegativeInfinity, topo.Single().Score);
        if (primeiros.Length != 1 || primeiros[0] != "sol") throw new Exception("primeiro lugar");
        var inicio = await db.SortedSetRangeByRankWithScoresAsync(chave, 0, 2);
        var ultima = inicio[^1].Score;
        var nomes = erro ? inicio.Select(x => x.Element).ToArray()
                         : await db.SortedSetRangeByScoreAsync(chave, double.NegativeInfinity, ultima);
        var melhores = await db.SortedSetLengthAsync(chave, double.NegativeInfinity, ultima, Exclude.Stop);
        Console.WriteLine($"registros={nomes.Length} posição do empate={melhores + 1}");
        var esperadas = oito.Select(l => l.Equipe).Prepend("sol");
        Exigir(nomes.Select(x => x.ToString()).SequenceEqual(esperadas)
               && melhores == 1, "corte no empate");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 04 aula
docker compose run --rm -T dev bash montar 04 erro

./m aula 04
./m erro 04
docker compose run --rm -T dev bash validar 04
```

A prova pede `registros=9 posição do empate=2` e confere Sol seguido de `t1` a `t8`. Oito é o número de equipes empatadas nesta rodada. A consulta inclui todas as equipes que alcançam a pontuação de corte. A versão com três registros ainda calcula corretamente a posição. É a lista de premiados que fica incompleta. Compare a segunda consulta com o corte inicial de índices 0 a 0. Aquele corte pede um nome e a posição 1. Como só Sol tem 21 pontos, incluir todos os empatados não acrescenta nomes.

Para experimentar esse corte em uma cópia, mude a consulta de `inicio` para os índices 0 e 0, escreva `string[] esperadas = ["sol"];` no lugar da declaração de `esperadas` e exija `melhores == 0`. Ninguém supera Sol, por isso a posição impressa é 1. Rode apenas `./m aula 04`. Espere `registros=1 posição do empate=1`. Nesse caso até o corte defeituoso acerta. Restaure as três linhas antes de rodar `docker compose run --rm -T dev bash validar 04`.

## O que acontece entre as duas consultas?

Suponha que a mesa corrija uma pontuação depois que você descobriu o valor da terceira linha. A segunda consulta pode enxergar outra rodada. Um corte feito na primeira e aplicado à segunda mistura decisões. O exercício fixa a classificação enquanto mede o empate. Para uma premiação oficial, selecione uma versão imutável da lista, use uma leitura consistente na fonte ou faça o cálculo junto ao conjunto em uma operação curta e isolada.

Há também um custo de memória. Se duzentas mil pessoas empatarem, ampliar automaticamente uma página pode estourar o limite de resposta. Mantenha o critério de classificação independente do tamanho do transporte. Entregue páginas físicas limitadas com indicação de que o empate continua e um cursor dentro da mesma versão.

Um edital oferece três bolsas e recebe oito candidatos com a mesma nota na borda. O programa pode simplesmente criar mais bolsas? A regra deve vir do edital. Neste exercício a obrigação é publicar todos os nomes. Uma seleção com número fixo de vagas precisaria de um desempate legítimo e reproduzível.

---

[A lista que já nasce ordenada](03%20-%20A%20lista%20que%20j%C3%A1%20nasce%20ordenada.md) · [Sumário](Sum%C3%A1rio.md) · [Um ponto precisa de comprovante](05%20-%20Um%20ponto%20precisa%20de%20comprovante.md)
