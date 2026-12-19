# 6. Resultados na ordem de quem procura

Joana não trouxe o papel. Ela escreve “praca artes”. Uma fotografia mostra a praça. A outra mostra um mercado e tem “Praça das Artes” na descrição. As duas servem. Qual merece a primeira posição?

## Faça uma aposta que possamos perder

A atendente sugere privilegiar o título. Quem catalogou a foto escolheu aquelas palavras para dizer do que ela trata. A descrição também menciona prédios vizinhos. É uma hipótese editorial. Se as fotos tivessem títulos como “Sem título 45”, seria uma hipótese bem pior.

O OpenSearch atribui uma pontuação aos resultados. No modelo padrão de relevância, a frequência de um termo no documento, sua raridade na coleção daquele campo e o tamanho do campo influem no cálculo. Uma ocorrência adicional não dobra automaticamente a nota. A mesma palavra pode ser comum nas descrições e rara nos títulos.

## Intervenha no cálculo em aulas/06.cs

Use uma consulta [multi_match](https://docs.opensearch.org/latest/query-dsl/full-text/multi-match/) para pedir o texto em dois campos. O tipo padrão `best_fields` aproveita a melhor contribuição entre eles. O sufixo `^4` amplia a contribuição de um campo. O texto do pedido aceita uma correspondência parcial, por isso até a carta cujo título só contém “Praça” pode participar da disputa.

Na variante defeituosa vamos favorecer deliberadamente a descrição. Observe a primeira colocada antes de olhar as notas.

```csharp
static partial class Acervo
{
    static object Pedido(string texto, bool peso = true) => new { multi_match = new {
        query = texto, fields = new[] { peso ? "titulo^4" : "titulo", peso ? "descricao" : "descricao^8" }
    } };
    public static async Task Aula06(bool erro, string[] args)
    {
        await Semear("ordem");
        var corpo = new { query = Pedido("praca artes", !erro) };
        var lista = await Buscar("ordem", corpo);
        var motivo = await Enviar("POST", "ordem/_explain/F-01", corpo);
        foreach (var h in lista) Console.WriteLine($"{Id(h)} nota={h!["_score"]}");
        Console.WriteLine(motivo["explanation"]!["description"]);
        Exigir((bool)motivo["matched"]! && Id(lista[0]) == "F-01", "pôr o título na frente");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 06 aula
docker compose run --rm -T dev bash montar 06 erro

./m aula 06
./m erro 06
docker compose run --rm -T dev bash validar 06
```

Com a prioridade do título, F-01 ficou na frente, com nota próxima de 2,45 na bancada. Ao privilegiar a descrição, F-02 assumiu a liderança. Nosso teste compara a identidade da vencedora. A pontuação exata pode variar com novos documentos e outras divisões do índice.

## Descubra a razão de uma vitória

Troque a última impressão por `Console.WriteLine(motivo.ToJsonString())`. Em [Explain](https://docs.opensearch.org/latest/api-reference/search-apis/explain/), siga `details` até encontrar o campo, o termo e os fatores multiplicados. Repita para F-02 mudando a rota. Faça a comparação dentro da mesma consulta. Uma nota 7 ao mudar o peso não significa que o usuário ficou três vezes mais satisfeito.

Em um catálogo de produtos, separe pesquisas por marca e por finalidade antes de propor um peso universal. Aumentar a força de um título recheado de nomes pode piorar a segunda tarefa.

Ainda há um defeito grave se abrirmos essa tela ao público. A carta apareceu entre as fotos. Quanto peso precisaríamos tirar dela para garantir privacidade? Qualquer resposta numérica deixa a possibilidade de a carta ser o único resultado.

---

[Campos com trabalhos diferentes](05%20-%20Campos%20com%20trabalhos%20diferentes.md) · [Sumário](Sum%C3%A1rio.md) · [Filtros, facetas e visibilidade](07%20-%20Filtros%2C%20facetas%20e%20visibilidade.md)
