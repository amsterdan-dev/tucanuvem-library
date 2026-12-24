# 11. Três buscas para julgar uma mudança

Joana encontrou a foto da praça. O responsável pelo mercado, no entanto, diz que agora precisa procurar mais. Antes de discutir preferências, a atendente escreve três pedidos em cartões e, no verso, a ficha que resolveria cada um.

| Pedido | Ficha desejada | Justificativa |
| --- | --- | --- |
| pracas | F-01 | A praça é o assunto da foto |
| mercado | F-02 | A foto mostra o edifício |
| ponte | M-03 | O visitante quer o mapa |

São **julgamentos de relevância**. Anote-os antes de rodar as consultas. Para outra tarefa, como reunir todas as imagens de uma região, uma lista de respostas aceitáveis seria mais útil que um vencedor.

## Dê um preço à segunda posição

Vamos considerar as três primeiras respostas. Encontrar a ficha em primeiro vale 1. Em segundo, 1 dividido por 2. Em terceiro, 1 dividido por 3. Ausência vale zero. A média desses valores recebe o nome de média dos inversos das posições, ou **MRR**. O sufixo `@3` registra a profundidade observada.

Faça a conta para as posições 0, 2 e 1. O zero indica ausência. A soma é 1,5. Dividindo pelos três pedidos, temos 0,5. Por que escrever `1.0 / i`? Com dois inteiros, `1 / 2` daria zero e a média cairia para um terço. A prova confere tanto as posições quanto as médias. No modo com defeito o candidato repete o controle, inclusive a média.

## Construa a comparação em aulas/11.cs

Carregue as mesmas fichas nas duas gerações. Mantenha restrição pública, profundidade e desempate por código. O candidato muda o tratamento das palavras e o peso dos campos. Na execução com defeito, reaplique o comportamento antigo ao candidato. O resultado empata com o controle. O que se perde é a melhoria prometida pela versão correta.

```csharp
static partial class Acervo
{
    public static async Task Aula11(bool erro, string[] args)
    {
        (string termo, string alvo)[] juizos = [("pracas", "F-01"), ("mercado", "F-02"), ("ponte", "M-03")];
        async Task<(int[] Posicoes, double Media)> Avaliar(string nome, bool atual)
        {
            await Semear(nome, atual);
            var posicoes = new List<int>();
            foreach (var (termo, alvo) in juizos)
            {
                var lista = await Buscar(nome, new { query = Publicas(Pedido(termo, atual)),
                    size = 3, sort = new[] { "_score", "codigo" } });
                posicoes.Add(lista.Select(Id).ToList().IndexOf(alvo) + 1);
            }
            var media = posicoes.Average(i => i == 0 ? 0 : 1.0 / i);
            Console.WriteLine($"{nome}: {string.Join(",", posicoes)} MRR@3={media:F3}");
            return (posicoes.ToArray(), media);
        }
        var antes = await Avaliar("controle", false);
        var depois = await Avaliar("candidato", !erro);
        if (!antes.Posicoes.SequenceEqual([0,2,1]) || antes.Media != 0.5)
            throw new Exception("referência de relevância");
        if (erro && (!depois.Posicoes.SequenceEqual(antes.Posicoes) || depois.Media != antes.Media))
            throw new Exception("controle da repetição");
        Exigir(depois.Posicoes.SequenceEqual([1,1,1]) && depois.Media == 1.0,
            "melhorar sem perder a ponte");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 11 aula
docker compose run --rm -T dev bash montar 11 erro

./m aula 11
./m erro 11
docker compose run --rm -T dev bash validar 11
```

O controle dá `0,2,1`. O candidato dá `1,1,1`. A média vai de 0,500 a 1,000. A ponte continua em primeiro. Uma média sozinha poderia esconder a piora de um pedido importante.

## Formule a próxima pesquisa

Qual componente merece o crédito? O ensaio comparou duas mudanças juntas. Rode mais duas combinações, uma com análise nova e peso antigo, outra com análise antiga e peso novo. Em uma cópia, acrescente `bool peso` como terceiro parâmetro de `Avaliar`. Conserve `Semear(nome, atual)` e use `Pedido(termo, peso)`. Passe `false, false` depois do nome do controle e `!erro, !erro` depois do nome do candidato. Antes de `var antes`, acrescente as duas chamadas abaixo.

```text
await Avaliar("analise", true, false);
await Avaliar("peso", false, true);
```

Rode `./m aula 11`. Qual das duas receitas entrega a foto de Joana entre os três primeiros resultados de “pracas”? Compare o primeiro número de cada trio. Depois confira o segundo, da busca por “mercado”.

Na bancada, `analise` deu `2,2,1` e `peso` deu `0,1,1`. Ambas chegaram a 0,667. Na primeira, Joana recebe a foto em segundo lugar. Na outra, a melhora em “mercado” compensa na média o desaparecimento da praça. Se olhar apenas a média, como ouvirá a reclamação de Joana? Restaure a aula antes de seguir.

O OpenSearch oferece também uma [API para avaliar rankings](https://docs.opensearch.org/latest/api-reference/search-apis/rank-eval/). Fazer a conta em C# aqui deixa visível o que conta como acerto. Esses três casos são testes de regressão locais. Para escolher uma versão em serviço, obtenha julgamentos independentes, reserve consultas que não participaram do ajuste e compare também buscas vazias, latência e permissões. Em um portal de documentos, uma única ficha restrita já deveria bloquear a entrega.

---

[Uma correção que chegou fora de ordem](10%20-%20Uma%20corre%C3%A7%C3%A3o%20que%20chegou%20fora%20de%20ordem.md) · [Sumário](Sum%C3%A1rio.md) · [Uma segunda estante em construção](12%20-%20Uma%20segunda%20estante%20em%20constru%C3%A7%C3%A3o.md)
