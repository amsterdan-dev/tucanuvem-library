# 7. Filtros, facetas e visibilidade

A carta desapareceu da lista. Joana vê duas fotos. Abaixo da caixa de busca, porém, aparece uma opção estranha, “Cartas (1)”. Alguém acabou de revelar que há correspondência sobre a praça.

## Desenhe os dois conjuntos

A busca por “praca” admite F-01, F-02 e C-04. A autorização pública admite as duas primeiras e M-03. A interseção contém apenas F-01 e F-02. É sobre essa interseção que queremos calcular os totais.

Chamamos de **faceta** uma dimensão pela qual o visitante pode explorar os resultados. Na nossa interface é o tipo do material. Para construí-la usamos uma [agregação de termos](https://docs.opensearch.org/latest/aggregations/bucket/terms/), que reúne documentos com o mesmo valor e conta cada grupo.

![Quando a restrição entra na consulta, há duas fotos. Quando só entra depois da contagem, surge também uma carta, mesmo com duas linhas na tela.](imagens/faceta.png)

## Faça a lista enganar o teste

Em `aulas/07.cs` mantenha um filtro no final, o `post_filter`. Ele restringe os itens devolvidos depois do cálculo das agregações. Em uma variante pare aí. Na outra, limite o conjunto já na [consulta booleana](https://docs.opensearch.org/latest/query-dsl/compound/bool/). O trecho `must` exige participação do pedido textual. `filter` exige autorização sem dar pontos extras.

```csharp
static partial class Acervo
{
    static object Publicas(object pedido) => new { @bool = new {
        must = pedido, filter = new { term = new { publico = true } }
    } };
    public static async Task Aula07(bool erro, string[] args)
    {
        await Semear("facetas");
        var pedido = Pedido("praca");
        var doc = await Enviar("POST", "facetas/_search?allow_partial_search_results=false", new {
            query = erro ? pedido : Publicas(pedido),
            post_filter = new { term = new { publico = true } },
            aggs = new { tipos = new { terms = new { field = "tipo" } } }
        });
        if ((bool)doc["timed_out"]!) throw new InvalidDataException("busca incompleta");
        var lista = doc["hits"]!["hits"]!.AsArray();
        var tipos = doc["aggregations"]!["tipos"]!["buckets"]!.AsArray();
        Console.WriteLine($"linhas={lista.Count} tipos={tipos.ToJsonString()}");
        bool Contem(string tipo, int quantidade) => tipos.Any(t =>
            (string)t!["key"]! == tipo && (int)t["doc_count"]! == quantidade);
        if (!lista.Select(Id).Order().SequenceEqual(["F-01","F-02"]) || !Contem("foto", 2))
            throw new Exception("controle das fotos públicas");
        if (erro && (tipos.Count != 2 || !Contem("carta", 1)))
            throw new Exception("controle da carta");
        Exigir(tipos.Count == 1, "proteger a contagem também");

        await Novo("permissoes", Modelo());
        var foto = new Ficha("F-05", "Praça", "Lembrança", "foto", false);
        var carta = new Ficha("C-06", "Praça", "Convite", "carta", true);
        foreach (var f in new[] { foto, carta })
            await Enviar("PUT", $"permissoes/_doc/{f.codigo}", f);
        await Enviar("POST", "permissoes/_refresh");
        var permitidas = await Buscar("permissoes", new { query = Publicas(pedido) });
        Exigir(permitidas.Select(Id).SequenceEqual(["C-06"]), "ler a permissão de cada ficha");
        Console.WriteLine("segunda coleção: C-06");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 07 aula
docker compose run --rm -T dev bash montar 07 erro

./m aula 07
./m erro 07
docker compose run --rm -T dev bash validar 07
```

As duas execuções imprimem `linhas=2`. Na falha também há um grupo `carta` com contagem 1. A prova verifica identificadores e grupos. Se testássemos só a quantidade de linhas, daríamos sinal verde para as duas versões. O que acontece se `timed_out` vier verdadeiro? Interrompemos a prova. Só aceitamos a falha planejada se as duas fotos corretas estiverem presentes e a contagem também incluir uma carta.

Se ocultarmos todas as cartas e liberarmos todas as fotos, a primeira lista também vai parecer correta. Como distinguir essa regra da permissão de cada ficha? Depois da primeira prova, o modo correto monta outra coleção de estudo em `permissoes`. Agora F-05 é uma foto particular e C-06 é uma carta pública. As duas mencionam a praça. Consulte só com `Publicas`. Confira `segunda coleção: C-06`.

## Quando ainda faz sentido filtrar no fim?

Imagine que existam mapas públicos da praça. Joana toca em “foto”. Pode ser útil manter os totais dos mapas para permitir mudar de ideia. A seleção de preferência pode ficar depois da contagem, desde que todo o conjunto já esteja autorizado. Na variante correta do exercício a segunda restrição de privacidade ficou redundante para isolarmos o efeito da primeira.

Em um sistema por equipes, construa as permissões no servidor e confira detalhe, sugestões, agregações e busca por ID. Quem pode falar livremente com o motor pode tentar outra rota. Nosso laboratório tem acesso direto e testa a construção da consulta, sem oferecer uma fronteira de autenticação.

Uma última cautela. Com milhares de tipos e vários fragmentos, os grupos mais frequentes podem esconder outros e ter contagens aproximadas. Não use os poucos grupos exibidos como prova universal de completude. O teste é exato para a coleção pequena que acabamos de carregar.

---

[Resultados na ordem de quem procura](06%20-%20Resultados%20na%20ordem%20de%20quem%20procura.md) · [Sumário](Sum%C3%A1rio.md) · [A segunda página que repetiu o primeiro item](08%20-%20A%20segunda%20p%C3%A1gina%20que%20repetiu%20o%20primeiro%20item.md)
