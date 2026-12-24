# 3. Quem resolve cada campo

Uma voluntária reconhece Vento de longe. Quando alguém pede a autoria, ela precisa consultar a pasta dos artistas. Gostaríamos que a pasta continuasse fechada durante toda a manhã se ninguém fizer essa pergunta.

## Separe a escolha da obra da escolha dos campos

O pedido do totem tem dois níveis. No primeiro escolhemos o destaque da sala. No segundo escolhemos o que queremos saber sobre ele.

```graphql
{
  destaque {
    titulo
  }
}
```

Imagine a execução de cima para baixo. A raiz devolve uma `Obra`. Esse objeto torna-se o ponto de partida das funções de título, número e autoria. Em GraphQL.NET, `c.Source` representa o objeto recebido do nível anterior.

![O destaque fornece a obra 1. A seleção decide se a resposta inclui o título Vento, a autoria Luz ou os dois.](imagens/campos.png)

As aulas compartilham arquivos C#, mas cada uma monta seu próprio esquema. Na aula 2 `titulo` estava na raiz. Agora a raiz oferece `destaque`. O título pertence à obra devolvida. Na aula 12 o totem vai consultar uma lista de obras.

## Construa a etiqueta em aulas/03.cs

Use `ObjectGraphType<Obra>` para que o compilador conheça o tipo de `Source`. Dentro de `Etiqueta` registre as propriedades que pertencem a todas as experiências. Acrescente `autoria` apenas nesta instância, com uma função que incrementa o contador. Na versão defeituosa antecipe a consulta à pasta já na raiz.

```csharp
static partial class Galeria
{
    static ObjectGraphType<Obra> Etiqueta()
    {
        var tipo = new ObjectGraphType<Obra> { Name = "Obra" };
        tipo.Field<NonNullGraphType<IntGraphType>>("id").Resolve(c => c.Source.Id);
        tipo.Field<NonNullGraphType<StringGraphType>>("titulo").Resolve(c => c.Source.Titulo);
        return tipo;
    }

    public static async Task Aula03(bool erro, string[] args)
    {
        int autores = 0;
        string Nome(Obra o) { autores++; return o.Artista == 7 ? "Luz" : "Bia"; }
        var tipo = Etiqueta();
        tipo.Field<StringGraphType>("autoria").Resolve(c => Nome(c.Source));
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("destaque", tipo).Resolve(_ => {
            if (erro) Nome(obras[0]);
            return obras[0];
        });
        using var esquema = new Schema { Query = raiz };
        var curta = await Executar(esquema, "{ destaque { titulo } }");
        if (curta["errors"] != null || (string?)curta["data"]?["destaque"]?["titulo"] != "Vento")
            throw new Exception("seleção de título inválida");
        var antes = autores;
        var r = await Executar(esquema, "{ destaque { autoria } }");
        Console.WriteLine($"autorias={antes}->{autores}");
        Exigir(r["errors"] == null && antes == 0 && autores == 1 && (string)r["data"]!["destaque"]!["autoria"]! == "Luz",
            "resolver autoria só quando pedida");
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

Antes de celebrar um contador em zero, confira a etiqueta. Se a seleção pedisse `texto` no lugar de `titulo`, a validação impediria a execução inteira. Também teríamos zero chamadas de autoria, mas a parede estaria vazia. A primeira consulta precisa devolver Vento sem erros.

O pedido do título deixa o contador em zero. O de autoria o leva a um. A variante ansiosa realiza uma busca extra em cada chamada. Compare as respostas impressas. Elas continuam visualmente iguais, embora o esforço tenha mudado.

## Uma seleção pequena garante pouco trabalho?

O formato devolvido acompanha o pedido, mas uma função ainda pode carregar toda a tabela de artistas para escolher um nome. O executor não conhece esse custo. Quando introduzirmos o banco, vamos medir os comandos em vez de inferir eficiência pelo tamanho da resposta.

Em `Aula03`, depois de `Exigir`, acrescente `await Executar(esquema, "{ destaque { id titulo autoria } }");`. Assim a consulta extra não muda os contadores da prova. Preveja o JSON e rode `./m aula 03`. Confira se a consulta extra devolve os valores 1, Vento e Luz. Depois tire as chaves internas, deixando só `{ destaque }`. Repita o comando e observe o erro de seleção. A [regra para campos de objeto](https://graphql.org/learn/schema/) exige que se diga quais partes serão lidas. Um texto simples já é um valor final. Um objeto precisa de uma seleção. Retire a linha extra e repita a aula para conferir a recuperação.

Em um catálogo de viagens, pense num preço convertido para outra moeda. Se a cotação exigir uma chamada externa, em qual nível colocaria a chamada? Faça a conversão depender do campo solicitado. Mais tarde ainda precisaremos descobrir se trinta preços podem compartilhar uma única cotação.

---

[O contrato da exposição](02%20-%20O%20contrato%20da%20exposi%C3%A7%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [Um pedido pela rede](04%20-%20Um%20pedido%20pela%20rede.md)
