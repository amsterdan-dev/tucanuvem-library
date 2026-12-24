# 13. Trocar o índice de portas abertas

A placa do balcão diz “Consulta”. Enquanto Joana caminha até lá, alguém precisa trocar a estante que fica atrás da placa. Há um jeito ruim de fazer isso em dois movimentos. Tire a placa e depois coloque outra. O que acontece se uma pessoa chegar entre os dois?

## Mantenha o endereço

Um **alias** é um nome pelo qual podemos consultar um índice. Usaremos `consulta` como nome permanente. `antiga` e `nova` continuam sendo nomes concretos. O [gerenciamento de aliases](https://docs.opensearch.org/latest/api-reference/alias/aliases-api/) aceita várias ações na mesma mudança atômica. Podemos retirar o vínculo anterior e criar o novo sem publicar um estado intermediário com a placa ausente.

Escreva antes a condição de aprovação. A leitura anterior deve vir da antiga. A posterior, da nova. Para uma leitura em andamento, ambas as origens são aceitáveis, desde que venha exatamente o mapa M-03. Um erro, uma lista vazia ou duas cópias devem interromper o teste.

## Construa a janela de perigo em aulas/13.cs

Lance oito consultas e guarde as tarefas. Usar `ToList` é importante. Só montar a expressão LINQ deixaria a enumeração para depois da mudança. Uma consulta em andamento pode terminar cedo. Por isso a versão com defeito ainda faz uma leitura obrigatória entre as duas chamadas e espera sua resposta. Assim a reprodução da falha não depende de sorte.

```csharp
static partial class Acervo
{
    static object Ligar(string nome) => new { add = new { index = nome, alias = "consulta" } };
    static object Soltar(string nome) => new { remove = new { index = nome, alias = "consulta" } };
    static async Task Trocar(params object[] actions)
    {
        var r = await Enviar("POST", "_aliases", new { actions });
        Exigir((bool)r["acknowledged"]!, "troca sem confirmação");
    }
    static async Task<string> Consultar()
    {
        var r = await Enviar("POST", "consulta/_search?allow_partial_search_results=false",
            new { query = Publicas(Pedido("ponte")) }, 404);
        if ((int?)r["status"] == 404) return "ausente";
        Exigir(!(bool)r["timed_out"]!, "consulta incompleta");
        var hit = r["hits"]!["hits"]!.AsArray().Single();
        Exigir(Id(hit) == "M-03", "outra ponte");
        return (string)hit!["_index"]!;
    }
    public static async Task Aula13(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await Trocar(Ligar("antiga"));
        if (!await Igual(db, "nova")) throw new Exception("candidata atrasada");
        var inicio = await Consultar();
        var emCurso = Enumerable.Range(0, 8).Select(_ => Consultar()).ToList();
        if (erro)
        {
            await Trocar(Soltar("antiga"));
            emCurso.Add(Consultar());
            await emCurso.Last();
            await Trocar(Ligar("nova"));
        }
        else await Trocar(Soltar("antiga"), Ligar("nova"));
        var respostas = await Task.WhenAll(emCurso);
        var fim = await Consultar();
        if (!await Igual(db, "consulta")) throw new Exception("conteúdo incorreto");
        Console.WriteLine($"{inicio} | {string.Join(",", respostas)} | {fim}");
        if (inicio != "antiga" || fim != "nova" || (erro && respostas[^1] != "ausente"))
            throw new Exception("controle da troca");
        Exigir(respostas.All(s => s is "antiga" or "nova"),
            "manter o endereço durante a troca");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 13 aula
docker compose run --rm -T dev bash montar 13 erro

./m aula 13
./m erro 13
docker compose run --rm -T dev bash validar 13
```

Veja os nomes antes e depois das barras. É possível que todas as oito respostas venham da antiga. O teste não exige uma distribuição específica. Na execução ruim aparece `ausente`. A última chamada já voltou ao normal, o que explica por que uma verificação feita só depois da entrega perderia o incidente. A leitura obrigatória ocupa o último lugar na lista das respostas intermediárias. É nela que exigimos `ausente` na experiência com defeito.

## O que a troca resolve

Troque temporariamente `Preparar(db)` por `Preparar(db, true)`. A cópia sem a revisão 5 ainda encontra o mapa pelo título Ponte. O que mudou foi a descrição. O preparo recria as duas gerações e já liga o endereço à antiga. Rode `./m aula 13`. A comparação com o diário interrompe a promoção com “candidata atrasada”, deixando o endereço na antiga. É uma exceção distinta da falha planejada 42. Só avaliamos a disponibilidade entre a leitura inicial e a final da troca, depois da preparação. Reponha o argumento original. Depois da troca, repita a conferência pelo nome de consulta.

A atomicidade aqui pertence à associação entre nome e destino. Uma busca que já resolveu o endereço pode terminar com a edição anterior. Um ponto no tempo aberto pode continuar precisando dela. A troca também não compara as fichas por nós e não coordena uma transação com o PostgreSQL.

Faça uma inspeção em Docker depois de executar a variante boa.

```bash
docker compose exec -T busca curl -fsS http://127.0.0.1:9200/_alias/consulta
```

Procure `nova` como única chave de índice. Se uma chamada de troca perder a resposta, faça essa leitura antes de repetir a operação. Mantenha o caminho anterior disponível durante a janela de observação. A próxima decisão é quanto trabalho custa mantê-lo realmente utilizável.

---

[Uma segunda estante em construção](12%20-%20Uma%20segunda%20estante%20em%20constru%C3%A7%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [Uma volta sem perder as correções](14%20-%20Uma%20volta%20sem%20perder%20as%20corre%C3%A7%C3%B5es.md)
