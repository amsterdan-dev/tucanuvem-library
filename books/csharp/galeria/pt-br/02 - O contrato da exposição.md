# 2. O contrato da exposição

A equipe separa duas pilhas de etiquetas. A primeira tem títulos. A segunda traz observações internas. Se o visitante inventar uma pergunta sobre uma anotação que nunca foi oferecida, queremos perceber o problema antes de abrir a gaveta.

## Dê nome ao que está disponível

Em GraphQL, um **esquema** descreve os campos que podem ser pedidos e os tipos de suas respostas. Um **documento** contém o pedido do cliente. Esta é uma forma de escrever o nosso esquema na linguagem de definição, conhecida pela sigla SDL.

```graphql
schema { query: Consulta }
type Consulta {
  titulo: String!
}
```

`Consulta` é o ponto de partida da leitura. `String` indica texto. A exclamação promete que o campo não será nulo em uma resposta bem-sucedida. A consulta `{ titulo }` faz uma seleção de um campo. O nome do tipo fica no contrato, sem exigir que o visitante o repita em cada pedido.

## Escreva a mesma promessa com tipos C#

Abra `aulas/02.cs`. Usaremos o [GraphQL.NET 8.8.5](https://www.nuget.org/packages/GraphQL/8.8.5) travado em `Galeria.csproj`. Construa primeiro a raiz e associe uma função ao campo. Chame-a de **resolver** quando precisar conversar com a documentação. Ela sabe obter o valor solicitado.

Crie depois `Executar`. O executor lê o documento, verifica se ele respeita o esquema e só então busca os valores. Deixamos entradas opcionais para variáveis, serviços e regras adicionais. Por enquanto use os dois primeiros argumentos.

```csharp
static partial class Galeria
{
    static async Task<JsonNode> Executar(ISchema esquema, string consulta, Inputs? variaveis = null,
        IServiceProvider? servicos = null, IEnumerable<GraphQL.Validation.IValidationRule>? regras = null)
    {
        var executor = servicos?.GetService<IDocumentExecuter>() ?? new DocumentExecuter();
        var resultado = await executor.ExecuteAsync(o => {
            o.Schema = esquema;
            o.Query = consulta;
            o.Variables = variaveis;
            o.RequestServices = servicos;
            if (regras != null) o.ValidationRules = regras;
        });
        var texto = new GraphQLSerializer().Serialize(resultado);
        Console.WriteLine(texto);
        return JsonNode.Parse(texto)!;
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        var chamadas = 0;
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field<NonNullGraphType<StringGraphType>>("titulo")
            .Resolve(_ => { chamadas++; return obras[0].Titulo; });
        if (erro) raiz.Field<StringGraphType>("segredo").Resolve(_ => { chamadas++; return "interno"; });
        using var esquema = new Schema { Query = raiz };
        var a = await Executar(esquema, "{ titulo }");
        var b = await Executar(esquema, "{ segredo }");
        Exigir((string)a["data"]!["titulo"]! == "Vento" && b["errors"] != null && chamadas == 1,
            "impedir execução de seleção desconhecida");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 02 aula
docker compose run --rm -T dev bash montar 02 erro

./m aula 02
./m erro 02
docker compose run --rm -T dev bash validar 02
```

## Por que contar chamadas?

O pedido conhecido produz `data.titulo` com “Vento”. O outro devolve `errors`. O contador fica em um, mesmo depois de dois pedidos. Essa é a evidência de que a seleção desconhecida foi recusada antes de executar a função. Na falha cadastramos `segredo` por engano e o executor atende às duas solicitações.

Faça um terceiro pedido. O atalho executa a aula com as consultas do arquivo. Para experimentar outra, acrescente estas linhas dentro de `Aula02`, depois da chamada a `Exigir` e antes da chave que encerra o método.

```cs
await Executar(esquema, "{ Titulo }");
Console.WriteLine($"chamadas={chamadas}");
```

Rode `./m aula 02`. No terceiro pedido, a inicial de `Titulo` mudou de minúscula para maiúscula. Procure a mensagem de [validação](https://graphql.org/learn/validation/) e confira `chamadas=1`. Só a primeira seleção chegou ao resolver. Depois retire as duas linhas e repita o comando. O pedido extra e a impressão do contador devem desaparecer.

A lista de campos disponíveis resolve a pergunta “isso existe?”. Para uma nota que a equipe pode ler e o visitante não, precisamos ainda de uma decisão sobre a pessoa que pede. Volte a essa distinção no capítulo 6.

## Desenhe a evolução

Uma única string não diz a qual gravura pertence. Desenhe agora uma caixa para a obra e duas pequenas caixas dentro dela, uma com o número e outra com o título. Vamos usar essa estrutura para pedir apenas a parte que interessa a cada tela.

---

[Uma etiqueta para cada parede](01%20-%20Uma%20etiqueta%20para%20cada%20parede.md) · [Sumário](Sum%C3%A1rio.md) · [Quem resolve cada campo](03%20-%20Quem%20resolve%20cada%20campo.md)
