# 10. O último quadro da página

O guia cabe na mão e exibe duas gravuras de cada vez. Uma visitante para em Pátio. Enquanto ela conversa com a artista, chega uma nova gravura no fim da mostra. Ela toca em “continuar”. Qual deve ser a primeira obra da próxima tela?

## Marque uma fronteira

A primeira leitura entregou 1 e 2. A segunda deve encontrar os códigos públicos maiores que 2 em ordem crescente. O código 4 ainda está reservado. Se a nova entrada receber 5, esperamos 3 e 5.

A marca que acompanha a resposta é chamada **cursor**. O cliente a guarda e a devolve sem precisar entender a implementação. Usaremos um prefixo seguido do código em Base64. Essa representação pode ser lida e alterada pelo cliente. Ela não concede acesso a nada.

## Implemente a continuação em aulas/10.cs

Decida quais marcas aceitar. Uma entrada ausente inicia a lista. Prefixo errado, texto malformado e número inválido interrompem o pedido. Defina duas obras por padrão e um teto de três. Recuse tamanhos fora do intervalo antes da chamada ao banco.

Releia `Listar` no capítulo 8. O predicado de visibilidade, o limite e a ordem trabalham juntos. Sem uma [ordem determinística](https://www.postgresql.org/docs/18/queries-limit.html), a noção de continuar depois da última linha seria frágil. O parâmetro `ajustar` está reservado para testar a evolução do tipo mais adiante.

```csharp
static partial class Galeria
{
    static string Marca(int id) => Convert.ToBase64String(Encoding.UTF8.GetBytes($"obra:{id}"));
    static int Codigo(string? marca)
    {
        if (marca == null) return 0;
        try
        {
            string texto = Encoding.UTF8.GetString(Convert.FromBase64String(marca));
            if (texto.StartsWith("obra:", StringComparison.Ordinal) &&
                int.TryParse(texto[5..], out var id) && id > 0) return id;
        }
        catch (FormatException) { }
        throw new ExecutionError("Marcador inválido");
    }
    static Schema Vitrine(Leituras bd, bool ignorar = false,
        Action<ObjectGraphType<Obra>>? ajustar = null)
    {
        var tipo = ComAutoria(bd);
        ajustar?.Invoke(tipo);
        tipo.Field<StringGraphType>("cursor").Resolve(c => Marca(c.Source.Id));
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("obras", new ListGraphType(tipo))
            .Argument<IntGraphType>("primeiras").Argument<StringGraphType>("apos")
            .ResolveAsync(async c => {
                int n = c.GetArgument("primeiras", 2);
                if (n is < 1 or > 3) throw new ExecutionError("Escolha de 1 a 3 obras");
                int fim = Codigo(c.GetArgument<string?>("apos"));
                return await bd.Listar(ignorar ? 0 : fim, n);
            });
        return new Schema { Query = raiz };
    }

    public static async Task Aula10(bool erro, string[] args)
    {
        await MontarMostra();
        var bd = new Leituras();
        using var esquema = Vitrine(bd, erro);
        var a = await Executar(esquema, "{ obras { id cursor } }");
        if (a["errors"] != null || !a["data"]!["obras"]!.AsArray()
            .Select(o => (int)o!["id"]!).SequenceEqual([1, 2]))
            throw new Exception("primeira página");
        string cursor = (string)a["data"]!["obras"]![1]!["cursor"]!;
        await using var db = await Abrir();
        await Alterar(db, "insert into obra values(5,'Norte',8,true,1)");
        var b = await Executar(esquema, "query($c:String!){obras(apos:$c){id}}",
            new Inputs(new Dictionary<string, object?> { ["c"] = cursor }));
        var ids = b["data"]!["obras"]!.AsArray().Select(x => (int)x!["id"]!);
        var ruim = await Executar(esquema, "{ obras(primeiras:500){ id } }");
        Exigir((string?)ruim["errors"]?[0]?["message"] == "Escolha de 1 a 3 obras" &&
            b["errors"] == null && bd.Total == 2 && ids.SequenceEqual([3,5]),
            "continuar pelo último código visto");
        bd.Total = 0;
        var unica = await Executar(esquema, "{ obras(primeiras:1){ id } }");
        var zero = await Executar(esquema, "{ obras(primeiras:0){ id } }");
        if (!JsonNode.DeepEquals(unica, JsonNode.Parse("""{"data":{"obras":[{"id":1}]}}""")) ||
            (string?)zero["errors"]?[0]?["message"] != "Escolha de 1 a 3 obras" || bd.Total != 1)
            throw new Exception("limite inferior da página");
        bd.Total = 0;
        var maximo = await Executar(esquema, "{ obras(primeiras:3){ id } }");
        var acima = await Executar(esquema, "{ obras(primeiras:4){ id } }");
        if (maximo["errors"] != null || !maximo["data"]!["obras"]!.AsArray()
                .Select(o => (int)o!["id"]!).SequenceEqual([1, 2, 3]) ||
            (string?)acima["errors"]?[0]?["message"] != "Escolha de 1 a 3 obras" || bd.Total != 1)
            throw new Exception("limite superior da página");
        bd.Total = 0;
        var invalido = await Executar(esquema, """{ obras(apos:"!"){id} }""");
        if ((string?)invalido["errors"]?[0]?["message"] != "Marcador inválido" || bd.Total != 0)
            throw new Exception("cursor deveria falhar antes do banco");
        string primeiro = (string)a["data"]!["obras"]![0]!["cursor"]!;
        async Task<int[]> Depois(string marca)
        {
            var pagina = await Executar(esquema, "query($c:String!){obras(apos:$c){id}}",
                new Inputs(new Dictionary<string, object?> { ["c"] = marca }));
            if (pagina["errors"] != null) throw new Exception("consulta inesperada");
            return pagina["data"]!["obras"]!.AsArray().Select(x => (int)x!["id"]!).ToArray();
        }
        if (!(await Depois(primeiro)).SequenceEqual([2, 3]) || (await Depois(Marca(5))).Length != 0 ||
            bd.Total != 2) throw new Exception("fronteiras da página");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 10 aula
docker compose run --rm -T dev bash montar 10 erro

./m aula 10
./m erro 10
docker compose run --rm -T dev bash validar 10
```

Teste também a menor janela. Com `primeiras:1` deve sair apenas a obra 1. Com `primeiras:0` espere a mesma mensagem de limite da tentativa com 500. Confira que só a janela válida soma uma leitura. Faça a mesma comparação na outra borda. Há quatro obras públicas após a chegada de Norte. Um pedido de três deve entregar os códigos 1, 2 e 3. O de quatro deve falhar antes do SQL. Só pedir 500 deixaria passar por engano um teto de quatro. Recomece a contagem antes de testar o cursor ilegível.

Na falha o servidor aceita o cursor, mas volta ao começo. A prova espera 3 e 5. O pedido de quinhentas obras devolve um erro e o contador de leituras permanece em duas. Depois zeramos o contador. O marcador `"!"` deve devolver “Marcador inválido” sem consultar o banco. Recomeçamos após a obra 1 e vemos 2 e 3. A consulta após a última obra pública, 5, devolve uma lista vazia. A ausência de resultados também exigiu uma leitura. Por isso agora contamos duas novas consultas.

## O que essa página garante?

A nova obra 5 entra na visita. O percurso acompanha uma coleção viva. Um relatório de fechamento poderia exigir uma fotografia fixa do início da consulta. Para esse outro caso registre uma versão do conjunto ou trabalhe com uma vista estável. Se a ordenação for por título, inclua o código como desempate e pense no que acontece quando alguém renomeia a obra.

Nosso formato reduzido não implementa todas as convenções de [conexões e paginação](https://graphql.org/learn/pagination/). Se precisar informar se há mais itens, busque um registro além do pedido, derive o indicador e retire a sobra. Não deduza que há próxima página só porque a atual veio cheia. A última página do exercício também tem dois itens.

---

[Uma ida para muitos artistas](09%20-%20Uma%20ida%20para%20muitos%20artistas.md) · [Sumário](Sum%C3%A1rio.md) · [Quanto custa abrir uma vitrine](11%20-%20Quanto%20custa%20abrir%20uma%20vitrine.md)
