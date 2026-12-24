# 14. O dia em que os totais coincidiram

O caixa conta seis reais em vendas. A lista da barraca também soma seis. Alguém já está guardando os papéis quando Rita pergunta por que o seu café aparece com o preço do bolo.

## Cubra a coluna dos totais

| Venda | Lista da barraca | Diário da feira |
| --- | ---: | ---: |
| a | 200 | 400 |
| b | 400 | 200 |
| Soma | 600 | 600 |

Os erros se anulam na soma. Conferir as duas origens por identidade é o primeiro passo da **conciliação**. Para cada venda precisamos saber se ela existe nos dois lados e se representa o mesmo valor.

Aqui vamos comparar compras brutas confirmadas em uma feira, com uma única moeda. Não misturaremos a carga inicial nem trataremos um estorno posterior como se a compra original tivesse desaparecido. Em outro acordo de fechamento, a confirmação das devoluções precisaria de seu próprio conjunto de eventos e chaves.

## Preserve as ausências em aulas/14.cs

Crie uma tabela temporária com uma linha por chave do arquivo externo fictício. Uma repetição de chave interrompe a importação em vez de substituir silenciosamente o primeiro valor. Trabalhe com a mesma conexão durante a comparação, porque o objeto temporário pertence à sessão.

Use [junção externa completa](https://www.postgresql.org/docs/18/queries-table-expressions.html) para conservar itens que só existem de um lado. `IS DISTINCT FROM` detecta tanto um valor divergente quanto um valor ausente diante de outro presente. Uma comparação comum com `<>` deixaria a situação com nulo sem uma decisão verdadeira.

```csharp
static partial class Razao
{
    static async Task<string[]> Comparar(NpgsqlConnection db, bool soTotal,
        params (string chave, long valor)[] itens)
    {
        await Alterar(db, "create temp table if not exists externo(chave text primary key, valor bigint not null); truncate externo");
        foreach (var (id, v) in itens)
            await Alterar(db, "insert into externo values ($1,$2)", id, v);
        if (soTotal && (bool)(await Valor(db, """
            select (select sum(valor) from externo)=(select sum(valor) from movimento where debito=2 and credito=3)
            """))!)
        {
            Console.WriteLine("Totais iguais. Comparação por chave omitida.");
            return [];
        }
        await using var cmd = Comando(db, """
            with vendas as (select chave,valor from movimento where debito=2 and credito=3)
            select chave, e.valor, v.valor from externo e full join vendas v using(chave)
            where e.valor is distinct from v.valor order by chave
            """);
        await using var leitor = await cmd.ExecuteReaderAsync();
        var diferencas = new List<string>();
        while (await leitor.ReadAsync())
        {
            diferencas.Add(leitor.GetString(0));
            string Campo(int i) => leitor.IsDBNull(i) ? "ausente" : leitor.GetInt64(i).ToString();
            Console.WriteLine($"{leitor.GetString(0)} externo={Campo(1)} interno={Campo(2)}");
        }
        return diferencas.ToArray();
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        await Pagar("a",400);
        await Pagar("b",200);
        Console.WriteLine("trocas");
        var trocas = await Comparar(db, erro, ("a",200), ("b",400));
        Console.WriteLine("faltas");
        var faltas = await Comparar(db, false, ("b",200), ("c",400));
        Console.WriteLine("limpo");
        var limpo = await Comparar(db, false, ("a",400), ("b",200));
        Console.WriteLine($"diferenças={trocas.Length},{faltas.Length},{limpo.Length}");
        Exigir(trocas.SequenceEqual(["a","b"]) && faltas.SequenceEqual(["a","c"]) && limpo.Length == 0,
            "encontrar duas diferenças com total igual");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 14 aula
docker compose run --rm -T dev bash montar 14 erro

./m aula 14
./m erro 14
docker compose run --rm -T dev bash validar 14
```

## Leia os três casos

Procure os títulos `trocas`, `faltas` e `limpo`. A última linha da comparação correta resume os três casos com `diferenças=2,2,0`. Onde uma venda faltar, você verá `ausente` na coluna correspondente.

O primeiro conjunto aponta `a` e `b`. A venda `a` tem 200 no arquivo e 400 no diário. A venda `b` apresenta o inverso. Com `soTotal` ativo, o caminho defeituoso soma 600 de cada lado e encerra a comparação antes de olhar as chaves. Procure `Totais iguais. Comparação por chave omitida.` no lugar dessas duas diferenças. O teste rejeita a lista vazia que o chamador recebeu.

O segundo conjunto aponta `a`, que só está no diário, e `c`, presente só no arquivo. O terceiro deve voltar vazio. Um relatório que acusa todas as linhas por precaução falharia no caso limpo.

## Antes de declarar uma perda

Confirme o intervalo de fechamento, o significado da chave, a unidade e o momento em que cada sistema reconhece uma venda. Um arquivo de outro turno pode gerar uma longa lista de falsos alarmes. Preserve as duas fontes e registre a resolução de cada divergência. Alterar uma origem para fazer o relatório fechar eliminaria justamente a evidência que precisávamos investigar.

---

[Um extrato que explica o saldo](13%20-%20Um%20extrato%20que%20explica%20o%20saldo.md) · [Sumário](Sum%C3%A1rio.md) · [Fechar a feira depois da interrupção](15%20-%20Fechar%20a%20feira%20depois%20da%20interrup%C3%A7%C3%A3o.md)
