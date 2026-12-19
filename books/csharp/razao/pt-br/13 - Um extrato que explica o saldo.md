# 13. Um extrato que explica o saldo

O extrato de Rita termina em oito reais. Ela quer saber se os quatro reais do bolo foram devolvidos antes ou depois da segunda compra. O último número sozinho não responde.

## Faça uma conta que se arrasta pela página

Registre uma carga de 1.000, a compra `z` de 400, a compra `a` de 200 e a devolução de `z`. Partindo de zero, escreva cada saldo depois de incorporar a linha da vez.

| Chave | Variação no vale | Saldo |
| --- | --- | --- |
| entrada | +1.000 | 1.000 |
| z | -400 | 600 |
| a | -200 | 400 |
| volta | +400 | 800 |

Observe que `z` ocorreu antes de `a`. Os nomes das vendas não contam a história em ordem temporal.

## Preserve cada linha em aulas/13.cs

Uma agregação comum com `sum` pode devolver um total só. Uma [função de janela](https://www.postgresql.org/docs/18/functions-window.html) mantém as linhas originais e calcula um resultado para cada uma. Use `rows unbounded preceding` para incluir da primeira linha até a corrente. A conta do vale é credora. Inverta o sinal interno ao construir a variação que Rita lê.

A escolha entre `chave` e `ordem` usa dois identificadores constantes do próprio programa. Nunca coloque uma string vinda do visitante nesse espaço do SQL. Os valores de dados continuam em parâmetros.

```csharp
static partial class Razao
{
    public static async Task Aula13(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        await Pagar("z",400);
        await Pagar("a",200);
        await Estornar("z","volta");
        var ordem = erro ? "chave" : "ordem";
        await using var cmd = Comando(db, $"""
            select chave,-assinado,
              sum(-assinado) over (order by {ordem} rows unbounded preceding)::bigint
            from pernas where conta=$1 order by {ordem}
            """, Vale);
        var serie = new List<long>();
        await using (var leitor = await cmd.ExecuteReaderAsync())
        {
            while (await leitor.ReadAsync())
            {
                serie.Add(leitor.GetInt64(2));
                Console.WriteLine($"{leitor.GetString(0)} {leitor.GetInt64(1)} -> {serie.Last()}");
            }
        }
        Exigir(serie.SequenceEqual([1000L,600L,400L,800L]) && serie.Last() == await SaldoVale(db),
            "reconstruir o saldo em ordem de lançamento");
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

## Confira a ordem duas vezes

A ordenação dentro da janela define a sequência da soma. A ordenação externa define a sequência apresentada. Tirar a segunda não garante que as linhas chegarão na mesma ordem do cálculo. No defeito usamos a ordem alfabética nas duas partes. A série intermediária muda e o último valor fica em 800. Testar só a última linha não basta.

Na feira essas operações aconteceram em sequência e as compras de um vale passam pelo mesmo bloqueio. A identidade `ordem` representa o critério de lançamento definido neste exercício. Em operações gerais, números de sequência podem ter lacunas ou ser atribuídos antes da confirmação. Não use a maior identidade vista como prova universal de que todas as transações anteriores terminaram.

## Monte uma página seguinte

Se os quatro lançamentos fossem divididos em páginas de dois, o primeiro saldo da segunda página teria de considerar os 600 anteriores. Uma saída é calcular a janela antes de recortar a página. Outra é obter saldo inicial e movimentos no mesmo recorte consistente. Evite somar apenas o que aparece na tela e chamar isso de saldo disponível.

---

[Quem pode mudar o passado](12%20-%20Quem%20pode%20mudar%20o%20passado.md) · [Sumário](Sum%C3%A1rio.md) · [O dia em que os totais coincidiram](14%20-%20O%20dia%20em%20que%20os%20totais%20coincidiram.md)
