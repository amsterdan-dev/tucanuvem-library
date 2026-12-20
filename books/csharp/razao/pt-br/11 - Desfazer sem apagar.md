# 11. Desfazer sem apagar

O bolo caiu antes de ser entregue. A dona da barraca concorda em devolver quatro reais ao vale de Rita. No fim da tarde, como distinguir uma venda cancelada de uma venda que nunca aconteceu?

## Escreva uma segunda partida

A compra debitou o vale e creditou a barraca em 400 centavos. Para um estorno total, faça o movimento inverso com o mesmo valor. Guarde uma chave nova e uma referência à compra original. Preserve a carga inicial, a venda e a devolução.

O saldo volta a dez reais. Essa é apenas uma das condições de aceitação. Precisamos reconhecer a compra que motivou a devolução e provar que uma nova tentativa não devolve a quantia outra vez.

## Deixe o banco copiar o valor em aulas/11.cs

Evite pedir ao atendente que digite os quatro reais de novo. Obtenha o montante e inverta as contas com `insert ... select`. Aceite apenas uma venda original na direção prevista. Adquira o mesmo bloqueio de quem gasta o vale. A restrição de unicidade em `estorna` impede duas inversões integrais sobre a mesma origem, mesmo que as chaves dos pedidos sejam diferentes.

```csharp
static partial class Razao
{
    static async Task<bool> Estornar(string original, string chave)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Valor(db, "select id from conta where id=2 for update");
        if (await Valor(db, """
            select valor from movimento
            where chave=$1 and debito=2 and credito=3 and estorna is null
            """, original) is not long valor) return false;
        if (await Recibo(db, chave, valor) == 0) return false;
        var n = await Alterar(db, """
            insert into movimento(chave,debito,credito,valor,estorna)
            select $1,credito,debito,valor,chave from movimento where chave=$2
            on conflict(estorna) do nothing
            """, chave, original);
        if (n == 0) return false;
        await tx.CommitAsync();
        return true;
    }

    public static async Task Aula11(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        await Pagar("torta",400);
        var corridas = await Task.WhenAll(Estornar("torta","a"), Estornar("torta","b"));
        string ganhou = corridas[0] ? "a" : "b";
        bool repetiu = await Estornar("torta", ganhou);
        bool semVenda = await Estornar("ausente","c");
        var prova = (bool)(await Valor(db, """
            select count(*)=1 and bool_and(chave=$1 and debito=3 and credito=2 and valor=400)
            from movimento where estorna='torta'
            """, ganhou))!;
        Exigir(corridas.Count(x => x) == 1 && !repetiu && !semVenda && prova &&
            await SaldoVale(db) == 1000 && await Orfaos(db) == 0, "localizar a devolução confirmada");
        Console.WriteLine($"devolução da torta localizada pela chave {ganhou}");

        await Diario(db);
        await Pagar("bolo",400);
        bool primeiro = await Estornar("bolo","volta");
        bool segundo = await Estornar("bolo","outra");
        Exigir(await Pagar("volta",400) == Saida.Conflito, "distinguir a devolução de uma compra");
        if (erro) await Alterar(db, "delete from movimento where chave in ('bolo','volta')");
        long linhas = (long)(await Valor(db, "select count(*) from movimento"))!;
        Console.WriteLine($"saldo={await SaldoVale(db)} registros={linhas} segundo={segundo}");
        Exigir(primeiro && !segundo && linhas == 3 && await Orfaos(db) == 0 &&
            await SaldoVale(db) == 1000, "guardar a compra e uma única inversão");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 11 aula
docker compose run --rm -T dev bash montar 11 erro

./m aula 11
./m erro 11
docker compose run --rm -T dev bash validar 11
```

O que significa `false` se o atendente perdeu a resposta? Significa apenas que **esta chamada** não criou uma devolução. Na primeira rodada, dois pedidos tentam estornar a torta. Repita a chave vencedora e peça também o estorno de uma venda inexistente. Ambas as chamadas retornam `false`. Para dizer ao cliente se recebeu o dinheiro, procure a venda e a chave vencedora juntas e confira direção e valor. `Task.WhenAll` reúne as duas tentativas, sem garantir qual chegou primeiro ao banco.

O programa prepara o caso do bolo em um diário novo. A devolução usa a chave `volta`. Agora peça uma compra de 400 com essa chave. É a situação da carga da aula 9 vista de outro ângulo. Também aqui o dinheiro voltou ao vale, mas dessa vez saiu da loja. A compra precisa receber um conflito. Só excluir as cargas da busca de pagamentos repetidos deixaria passar essa devolução. A segunda tentativa volta falsa. O recibo provisório dessa tentativa precisa desaparecer junto com a transação não confirmada. A verificação de órfãos detecta essa diferença.

## Construa uma falsificação convincente

O caminho ruim usa o privilégio de preparação do laboratório para apagar venda e devolução. A posição volta aos mesmos dez reais e a compra não está mais lá para explicar o que aconteceu. Agora a conferência acusa apenas um movimento e comprovantes sem partida.

```bash
docker compose exec -T db psql -U postgres -d feirinha -c "select chave,debito,credito,valor,estorna from movimento order by ordem"
./m sql -c "select chave,debito,credito,valor,estorna from movimento order by ordem"
```

Somente depois de executar `./m aula 11` você deve encontrar novamente `entrada`, `bolo` e `volta`, com a última referindo a segunda.

## Delimite a devolução

O modelo aceita estorno integral de uma compra e presume que a barraca ainda não foi paga. Uma devolução parcial exigiria controlar o total já compensado e impedir que a soma das partes excedesse a origem. A chave única da feira impediria até uma segunda parte legítima. Consulte o [modelo de transferências imutáveis](https://docs.tigerbeetle.com/reference/transfer/) para comparar alternativas. No nosso exercício ainda falta reduzir o poder de quem só precisa conferir os números.

---

[A resposta que se perdeu](10%20-%20A%20resposta%20que%20se%20perdeu.md) · [Sumário](Sum%C3%A1rio.md) · [Quem pode mudar o passado](12%20-%20Quem%20pode%20mudar%20o%20passado.md)
