# 6. Resultados na ordem de quem procura

Joana não trouxe o papel. Ela escreve “praca artes”. Uma fotografia mostra a praça. A outra mostra um mercado e tem “Praça das Artes” na descrição. As duas servem. Qual merece a primeira posição?

## Faça uma aposta que possamos perder

A atendente sugere privilegiar o título. Quem catalogou a foto escolheu aquelas palavras para dizer do que ela trata. A descrição também menciona prédios vizinhos. É uma hipótese editorial. Se as fotos tivessem títulos como “Sem título 45”, seria uma hipótese bem pior.

O OpenSearch atribui uma pontuação aos resultados. No modelo padrão de relevância, a frequência de um termo no documento, sua raridade na coleção daquele campo e o tamanho do campo influem no cálculo. Uma ocorrência adicional não dobra automaticamente a nota. A mesma palavra pode ser comum nas descrições e rara nos títulos.

## Intervenha no cálculo em aulas/06.cs

Use uma consulta [multi_match](https://docs.opensearch.org/latest/query-dsl/full-text/multi-match/) para pedir o texto em dois campos. O tipo padrão `best_fields` aproveita a melhor contribuição entre eles. O sufixo `^4` amplia a contribuição de um campo. Aqui basta corresponder a um dos termos analisados de “praca artes”. A carta entra na disputa pelo termo de “Praça” mesmo sem “Artes”. Isso é diferente de buscar um pedaço de palavra, como “aca” na aula 1. Na mesma bancada, a consulta por “aca” sozinha não trouxe nenhuma ficha. Com “praca artes” o motor devolveu F-01, C-04 e F-02 nessa ordem, com prioridade para o título.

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
        if (!lista.Select(Id).Order().SequenceEqual(["C-04", "F-01", "F-02"]))
            throw new Exception("controle dos três resultados");
        if (!(bool)motivo["matched"]! || (erro && Id(lista[0]) != "F-02"))
            throw new Exception("controle da prioridade");
        Exigir(Id(lista[0]) == "F-01", "pôr o título na frente");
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

Com a prioridade do título, F-01 ficou na frente, com nota próxima de 2,45 na bancada. Ao privilegiar a descrição, F-02 assumiu a liderança. Antes de conferir a vencedora, exigimos as duas fotos e a carta. Uma página limitada a um resultado poderia acertar o primeiro lugar e esconder o problema da carta. Também exigimos que a ficha consultada em `_explain` corresponda à busca. Na falha planejada, confirma também que foi F-02 quem tomou a frente. A pontuação exata pode variar com novos documentos e outras divisões do índice.

## Descubra a razão de uma vitória

Troque a última impressão por `Console.WriteLine(motivo.ToJsonString())`. Em [Explain](https://docs.opensearch.org/latest/api-reference/search-apis/explain/), siga `details` até encontrar o campo, o termo e os fatores multiplicados. Confirme `_id` igual a F-01. Repita para F-02 mudando a rota para `ordem/_explain/F-02` e confira o novo `_id`. Restaure a rota `ordem/_explain/F-01` e a impressão original antes de avançar. Faça a comparação dentro da mesma consulta. Uma nota 7 ao mudar o peso não significa que o usuário ficou três vezes mais satisfeito.

Em um catálogo de produtos, separe pesquisas por marca e por finalidade antes de propor um peso universal. Aumentar a força de um título recheado de nomes pode piorar a segunda tarefa.

Ainda há um defeito grave se abrirmos essa tela ao público. A carta apareceu entre as fotos. Quanto peso precisaríamos tirar dela para garantir privacidade? Qualquer resposta numérica deixa a possibilidade de a carta ser o único resultado.

---

[Campos com trabalhos diferentes](05%20-%20Campos%20com%20trabalhos%20diferentes.md) · [Sumário](Sum%C3%A1rio.md) · [Filtros, facetas e visibilidade](07%20-%20Filtros%2C%20facetas%20e%20visibilidade.md)
