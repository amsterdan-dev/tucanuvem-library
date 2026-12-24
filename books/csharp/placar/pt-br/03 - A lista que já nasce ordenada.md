# 3. A lista que já nasce ordenada

Para exibir os cinco primeiros, a equipe poderia consultar a pontuação de cada participante, ordenar tudo e jogar fora a maior parte da lista. A cada pedido repetiria o mesmo trabalho. Como a classificação muda menos vezes do que é consultada, vale investigar o que aconteceria se a própria escrita mantivesse a lista organizada.

Um [conjunto ordenado do Redis](https://redis.io/docs/latest/develop/data-types/sorted-sets/) associa um membro único a uma pontuação. Adicionar de novo o mesmo membro com outro valor atualiza sua posição. A escolha de qual número guardar vai determinar a ordem dos empates.

## Uma inversão que pega muita gente

Entre pontuações iguais, o Redis compara os bytes dos identificadores. Pedir a ordem inversa da lista também inverte essa ordem secundária. Se gravarmos 18 para Caju e Duna e lermos de trás para frente, Duna vem antes. Nosso regulamento editorial do telão pede Caju primeiro.

| Equipe | Pontos | Valor guardado | Índice crescente | Lugar |
| --- | ---: | ---: | ---: | ---: |
| caju | 18 | -18 | 0 | 1 |
| duna | 18 | -18 | 1 | 1 |
| lago | 12 | -12 | 2 | 3 |

Vamos inverter só o sinal da pontuação. Ler valores crescentes agora dá os maiores pontos primeiro e preserva a ordem dos nomes dentro do empate. Os identificadores são curtos e usam ASCII minúsculo. Se os nomes de exibição tiverem acentos, defina o critério de apresentação antes de supor que a ordem binária corresponde à ordem alfabética da língua.

## Percorra o conjunto uma vez

Em `aulas/03.cs`, `Montar` sempre começa uma lista descartável. `Quadro` percorre os itens já ordenados. Se a pontuação continua igual à anterior, copie o lugar anterior. Ao mudar a pontuação, o número de linhas vistas até ali conta todas as equipes melhores.

```csharp
using StackExchange.Redis;

static partial class Placar
{
    static async Task Montar(IDatabase db, string chave, IEnumerable<Linha> linhas, bool erro = false)
    {
        await db.KeyDeleteAsync(chave);
        foreach (var l in linhas)
            await db.SortedSetAddAsync(chave, l.Equipe, erro ? l.Pontos : -l.Pontos);
    }

    static async Task<Linha[]> Quadro(IDatabase db, string chave, bool erro = false)
    {
        var itens = await db.SortedSetRangeByRankWithScoresAsync(chave, 0, -1,
            erro ? Order.Descending : Order.Ascending);
        var saida = new List<Linha>();
        foreach (var item in itens)
        {
            int pontos = checked((int)(erro ? item.Score : -item.Score));
            long lugar = saida.Count > 0 && saida[^1].Pontos == pontos ? saida[^1].Lugar : saida.Count + 1;
            saida.Add(new(item.Element.ToString(), pontos, lugar));
        }
        return saida.ToArray();
    }

    public static async Task Aula03(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        const string chave = "{areia}:geral";
        await Montar(db, chave, Esperado, erro);
        var itens = await Quadro(db, chave, erro);
        long? indice = await db.SortedSetRankAsync(chave, "duna",
            erro ? Order.Descending : Order.Ascending);
        Console.WriteLine($"ordem={string.Join(",", itens.Select(x => x.Equipe))} índice={indice}");
        Exigir(itens.SequenceEqual(Esperado) && indice == 1, "ordem invertida");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 03 aula
docker compose run --rm -T dev bash montar 03 erro

./m aula 03
./m erro 03
docker compose run --rm -T dev bash validar 03
```

Considere a última execução correta. O índice da Duna é 1, embora o índice do Caju seja 0. Na execução defeituosa a ordem decrescente põe Duna antes de Caju e o índice de Duna passa a 0. Consulte o índice na mesma direção que usou para ler a lista. Os dois ocupam o lugar 1. O [comando ZRANK](https://redis.io/docs/latest/commands/zrank/) retorna uma posição física com base zero. Somar um não resolve um empate. Veja os valores efetivamente armazenados.

```bash
docker compose exec -T redis sh -c 'REDISCLI_AUTH="$(cat /chave/local)" redis-cli ZRANGE "{areia}:geral" 0 -1 WITHSCORES'
./m redis ZRANGE '{areia}:geral' 0 -1 WITHSCORES
```

O custo da passagem em C# cresce com os itens devolvidos. A consulta ainda pede o conjunto inteiro. Vamos reduzir essa leitura no próximo capítulo.

## Não esconda o desempate nas casas decimais

Uma alternativa tentadora soma uma fração baseada na hora de chegada. A [representação usada por ZADD](https://redis.io/docs/latest/commands/zadd/) é de ponto flutuante. Escolher frações sem conhecer os limites pode fazer duas marcas diferentes coincidirem. E uma posição de chegada não faz parte do regulamento. Nesta bancada guardamos pontos inteiros dentro da faixa exata e representamos o empate diretamente.

---

[Uma conexão para a equipe inteira](02%20-%20Uma%20conex%C3%A3o%20para%20a%20equipe%20inteira.md) · [Sumário](Sum%C3%A1rio.md) · [Oito empates cabem numa página?](04%20-%20Oito%20empates%20cabem%20numa%20p%C3%A1gina.md)
