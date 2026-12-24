# 8. A segunda página que repetiu o primeiro item

A atendente confere o catálogo duas fichas de cada vez. Anota F-01 e F-02. Antes de virar a página, uma colega cadastra A-00. F-02 aparece de novo. Quem errou a conta?

## Simule com cartões

Ponha as fichas públicas em ordem de código. Você tem F-01, F-02, M-03. Agora acrescente A-00 no começo. A instrução “pule duas” continua correta do ponto de vista aritmético. Ela pula A-00 e F-01. Ao juntar as páginas do ensaio com deslocamento, procure a sequência F-01, F-02, F-02, M-03. Outra sequência inesperada pede investigação.

![Pular dois itens na nova lista repete F-02. Continuar após F-02 na lista original entrega somente M-03.](imagens/paginas.png)

Há duas decisões distintas. Como marcar a fronteira? E sobre qual edição do catálogo vamos caminhar? [`search_after`](https://docs.opensearch.org/latest/search-plugins/searching-data/paginate/) recebe os valores de ordenação do último resultado. Um [ponto no tempo](https://docs.opensearch.org/latest/search-plugins/searching-data/point-in-time/), também chamado PIT, mantém uma vista estável ao longo de várias consultas.

## Transporte o marcador em aulas/08.cs

Crie o recorte e ordene por um código único. Se ordenasse por nota, acrescente o código como desempate. Copie o vetor `sort` que o servidor devolveu, na ordem e nos tipos originais. `DeepClone` permite colocá-lo em outra árvore JSON sem arrancá-lo da resposta anterior.

Há duas oportunidades de receber só parte do catálogo. Na [criação do PIT](https://docs.opensearch.org/latest/api-reference/search-apis/point-in-time-api/), `allow_partial_pit_creation=false` recusa abrir um recorte se faltar uma das partes do índice. Na pesquisa, `allow_partial_search_results=false` recusa uma resposta parcial. Um recorte pode ser perfeitamente estável e ter nascido incompleto. Na bancada o índice tem uma única parte, por isso não simulamos a perda de uma entre várias.

Na versão que usa o recorte, a requisição vai à rota de pesquisa sem nome do índice. A identidade da vista segue no corpo. Na variante com deslocamento, consultamos a edição corrente do índice. Deixamos o PIT aberto nas duas execuções para manter os demais passos iguais.

```csharp
static partial class Acervo
{
    public static async Task Aula08(bool erro, string[] args)
    {
        await Semear("paginas");
        var aberto = await Enviar("POST", "paginas/_search/point_in_time?keep_alive=1m&allow_partial_pit_creation=false");
        var id = (string)aberto["pit_id"]!;
        async Task<JsonArray> Pagina(JsonNode? cursor, bool viva = false)
        {
            var corpo = new JsonObject {
                ["query"] = JsonSerializer.SerializeToNode(Publicas(new { match_all = new { } })),
                ["size"] = 2, ["sort"] = new JsonArray("codigo")
            };
            if (!erro && !viva) corpo["pit"] = new JsonObject { ["id"] = id, ["keep_alive"] = "1m" };
            if (cursor != null)
            {
                if (erro) corpo["from"] = 2;
                else corpo["search_after"] = cursor.DeepClone();
            }
            var doc = await Enviar("POST", (erro || viva ? "paginas/" : "") +
                "_search?allow_partial_search_results=false", corpo);
            id = (string?)doc["pit_id"] ?? id;
            Exigir(!(bool)doc["timed_out"]!, "tempo de página");
            return doc["hits"]!["hits"]!.AsArray();
        }
        try
        {
            var a = await Pagina(null);
            await Enviar("PUT", "paginas/_doc/A-00?refresh=true", new Ficha("A-00", "Porto", "Rio"));
            await Enviar("PUT", "paginas/_doc/Z-99?refresh=true", new Ficha("Z-99", "Fim", "Bairro"));
            var b = await Pagina(a.Last()!["sort"]);
            var trilha = a.Concat(b).Select(Id).ToArray();
            Console.WriteLine(string.Join(", ", trilha));
            if (erro && !trilha.SequenceEqual(["F-01", "F-02", "F-02", "M-03"]))
                throw new Exception("controle do deslocamento");
            Exigir(trilha.SequenceEqual(["F-01", "F-02", "M-03"]),
                "visitar cada ficha do recorte uma vez");
            var viva = await Pagina(new JsonArray("F-02"), viva: true);
            var inicio = await Pagina(null, viva: true);
            Console.WriteLine("depois de F-02 no recorte: " + string.Join(", ", b.Select(Id)));
            Console.WriteLine("depois de F-02 hoje: " + string.Join(", ", viva.Select(Id)));
            if (!viva.Select(Id).SequenceEqual(["M-03", "Z-99"]) ||
                !inicio.Select(Id).SequenceEqual(["A-00", "F-01"]))
                throw new Exception("não distinguiu os recortes");
        }
        finally
        {
            await Enviar("DELETE", "_search/point_in_time", new { pit_id = new[] { id } });
        }
    }
}
```

```bash
docker compose run --rm -T dev bash montar 08 aula
docker compose run --rm -T dev bash montar 08 erro

./m aula 08
./m erro 08
docker compose run --rm -T dev bash validar 08
```

A sequência incorreta contém quatro códigos com F-02 repetido. A recuperada termina em M-03 com apenas três. A nova foto estará disponível numa nova visita.

## Separe os efeitos

Coloque duas fichas novas na mesa depois de receber a primeira página. A-00 entra antes do marcador. Z-99 entra depois dele. A consulta com o recorte original ainda termina em M-03. Usando apenas `search_after` na vista atual, recebemos M-03 e Z-99 depois de F-02. Se recomeçarmos a visita hoje, a primeira página passa a mostrar A-00 e F-01.

O código da ficha basta para o marcador da consulta corrente porque essa ordenação tem um campo único. Na visita com PIT, devolvemos ao motor todos os valores de ordenação recebidos. Faça mais uma prova. Retire só a inserção de Z-99. Em `./m aula 08` confira as duas linhas “depois de F-02”. Ambas terminam em M-03. O programa para com “não distinguiu os recortes”, pois a prova ainda espera Z-99 na consulta de hoje. Reponha a linha, rode de novo e veja Z-99 apenas na página de hoje.

Um relatório que precisa representar o início da conferência justifica manter recursos presos ao recorte. Uma vitrine em constante atualização pode aceitar uma vista mais recente. Libere o identificador com `finally` e estabeleça expiração. Se o recorte vencer, sinalize o reinício. Na API, vincule o marcador ao pedido, à ordem e às permissões e reveja a autorização a cada página.

---

[Filtros, facetas e visibilidade](07%20-%20Filtros%2C%20facetas%20e%20visibilidade.md) · [Sumário](Sum%C3%A1rio.md) · [O erro escondido dentro do lote](09%20-%20O%20erro%20escondido%20dentro%20do%20lote.md)
