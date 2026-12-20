# 9. A encomenda entregue duas vezes

Rita tocou duas vezes no botão de pagar. O valor é quatro reais e ainda há dez no vale. Desta vez há saldo para as duas chamadas. O bloqueio que acabamos de construir vai evitar a segunda cobrança?

## Identifique a intenção antes de enviar

Duas compras legítimas podem ter o mesmo preço. Se a barraca vende dois cafés iguais para a mesma pessoa, comparar só valor e cliente é insuficiente. A aplicação precisa distinguir a repetição da intenção de uma intenção nova.

Atribua uma chave à venda antes da primeira tentativa. Guarde-a para usar de novo se for preciso. A mesma chave com os mesmos dados deve produzir o efeito de uma compra. Chamamos essa propriedade de **idempotência**. Na feira, `Repetida` é uma confirmação de que reconhecemos a compra anterior. O texto da resposta pode mudar, o efeito econômico continua único.

## Volte ao código que reservou a chave

Em `Recibo` usamos [inserção com tratamento de conflito](https://www.postgresql.org/docs/18/sql-insert.html). A chave é única. Quando a inserção não cria uma linha, `Pagar` procura uma compra já confirmada daquele vale para aquela barraca. Compara o valor. Uma chave de carga ou de estorno também não deve ser aceita como pagamento repetido.

Essa consulta acontece antes de decidir sobre o saldo atual. Imagine uma primeira compra que consome o vale inteiro. A repetição precisa reconhecer o sucesso anterior mesmo quando já não há saldo para uma compra nova.

## Teste a carga e as três mensagens em aulas/09.cs

O diário começa com uma carga de 1.000 centavos sob a chave `entrada`. Peça uma compra de mesmo valor com essa chave. Repare no sentido do dinheiro. A carga põe crédito no vale. A compra tiraria crédito dele. Tratar a compra como repetida daria a impressão de que houve um pagamento sem que um único centavo chegasse à loja. Confira a resposta de conflito e o saldo intacto antes da disputa.

Dispare duas tentativas para a venda 18 e depois reuse a chave com 399 centavos. Na variante defeituosa, a segunda tentativa inventa uma chave.

```csharp
static partial class Razao
{
    public static async Task Aula09(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        if (await Pagar("entrada", 1000) != Saida.Conflito || await SaldoVale(db) != 1000)
            throw new Exception("a carga foi confundida com uma compra");
        var dupla = new Encontro();
        var r = await Task.WhenAll(Pagar("venda-18",400,dupla),
            Pagar(erro ? "nova-18" : "venda-18",400,dupla));
        var trocado = await Pagar("venda-18", 399);
        long saldo = await SaldoVale(db);
        Console.WriteLine($"{r[0]} {r[1]} outro valor={trocado} saldo={saldo}");
        Exigir(r.Contains(Saida.Confirmada) && r.Contains(Saida.Repetida)
            && trocado == Saida.Conflito && saldo == 600, "reconhecer a mesma intenção");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 09 aula
docker compose run --rm -T dev bash montar 09 erro

./m aula 09
./m erro 09
docker compose run --rm -T dev bash validar 09
```

Observe `Confirmada`, `Repetida` e `Conflito`. A ordem das duas primeiras pode mudar. Com a chave nova, o vale termina em 200 em vez de 600. A operação passou por todas as travas e gastou exatamente o que lhe foi pedido duas vezes.

## Defina o alcance da chave

Neste programa há uma feira, um vale e uma barraca. Num sistema com várias empresas, inclua o proprietário e o tipo da operação no escopo da chave. Compare também moeda, origem, destino e outros campos que alterem a intenção. Defina quanto tempo preservar o resultado e como tratar uma tentativa que falhou antes de confirmar. Aqui recusas por falta de saldo desfazem o recibo.

Compare com um [contrato público de tentativas idempotentes](https://docs.stripe.com/api/idempotent_requests). Não suponha que todos os serviços memorizam os mesmos erros ou pelo mesmo prazo.

---

[Duas compras disputam o último saldo](08%20-%20Duas%20compras%20disputam%20o%20%C3%BAltimo%20saldo.md) · [Sumário](Sum%C3%A1rio.md) · [A resposta que se perdeu](10%20-%20A%20resposta%20que%20se%20perdeu.md)
