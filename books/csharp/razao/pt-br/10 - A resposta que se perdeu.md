# 10. A resposta que se perdeu

A sopa já foi entregue. O caixa enviou a compra e a bateria do aparelho acabou antes de aparecer a resposta. Um segundo aparelho está disponível. A atendente sabe que não recebeu confirmação. Será que isso significa que a venda falhou?

## Desenhe a lacuna

No capítulo 7 interrompemos a operação antes de completar a escrita. Aqui a situação mudou. O banco confirmou recibo e lançamento. Só depois disso a resposta se perdeu. A pessoa do lado de fora pode ver uma tela vazia nos dois casos.

![Depois da confirmação a resposta se perde. Uma repetição com a mesma chave permite reconhecer a venda. Uma chave diferente pode iniciar outra compra.](imagens/repeticao.png)

## Provoque a perda em aulas/10.cs

Use `Recuperar` para chamar `Pagar`, confirmar o resultado dentro do ensaio e descartar a resposta para o cliente simulado. Lance uma exceção específica nesse único ponto. A nova tentativa volta a abrir uma conexão lógica e a iniciar uma transação. O estado necessário para a decisão está no PostgreSQL.

Faça dois ensaios com diários separados. No primeiro, Rita gasta 700 e restam 300. Quando o pedido de 700 volta, que pergunta o caixa deve fazer primeiro? Se verificar o saldo, vai negar uma compra já paga. Procure a chave antes. Mesma chave e mesmo valor recuperam a compra. Mudar o valor para 701 cria um conflito. Só uma chave nova pede outra avaliação de saldo.

No segundo ensaio, escolha 300 contra 1.000. Se só houvesse saldo para uma compra, uma segunda tentativa mal identificada poderia ser recusada por falta de saldo. Isso esconderia o defeito.

```csharp
static partial class Razao
{
    sealed class RespostaPerdida() : IOException("cliente saiu antes de ler");

    static async Task<Saida> Recuperar(string chave, long valor, bool trocar)
    {
        try
        {
            var saida = await Pagar(chave, valor);
            Exigir(saida == Saida.Confirmada, "preparar perda de resposta");
            throw new RespostaPerdida();
        }
        catch (RespostaPerdida)
        {
            return await Pagar(trocar ? chave + "-outra" : chave, valor);
        }
    }

    public static async Task Aula10(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        var reconhecida = await Recuperar("lanche", 700, false);
        var alterada = await Pagar("lanche", 701);
        var distinta = await Pagar("outro", 700);
        Exigir(reconhecida == Saida.Repetida && alterada == Saida.Conflito &&
            distinta == Saida.SemSaldo && await SaldoVale(db) == 300 && await Orfaos(db) == 0 &&
            (long)(await Valor(db, "select count(*) from movimento where debito=2"))! == 1,
            "procurar a compra antes de consultar o saldo");
        Console.WriteLine("lanche repetido, troca em conflito, outra compra sem saldo");

        await Diario(db);
        var r = await Recuperar("sopa", 300, erro);
        var linhas = (long)(await Valor(db, "select count(*) from movimento where debito=2"))!;
        Console.WriteLine($"resposta={r} compras={linhas} saldo={await SaldoVale(db)}");
        Exigir(r == Saida.Repetida && linhas == 1 && await SaldoVale(db) == 700,
            "repetir depois da confirmação perdida");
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

Ao repetir a mesma chave, esperamos uma compra, resposta `Repetida` e sete reais no vale. Com outra chave há duas compras e restam quatro. A validação já recuperou a compra correta. Repita o defeito e espere o código 42. Antes de restaurar, procure `entrada`, `sopa` e `sopa-outra` nas duas consultas equivalentes. Depois de executar a aula correta devem restar `entrada` e `sopa`.

```bash
./m erro 10
echo $?
docker compose exec -T db psql -U postgres -d feirinha -c "select chave,valor from movimento order by ordem"
./m sql -c "select chave,valor from movimento order by ordem"
./m aula 10
./m sql -c "select chave,valor from movimento order by ordem"
```

## O que este corte consegue provar?

A interrupção é criada pelo código depois de um commit conhecido pelo teste. Não simulamos a queda física da rede durante o commit, perda de disco ou troca do servidor principal. Uma falha durante o envio da confirmação pode deixar o cliente com resultado incerto. Use uma identidade persistente para procurar o efeito no lado que decide a operação. Não invente outra chave por causa de uma exceção genérica.

Para um erro de serialização em que o banco abortou a transação, a estratégia também precisa incluir a leitura e a decisão anteriores. Veja a orientação de [repetição da transação inteira](https://www.postgresql.org/docs/18/mvcc-serialization-failure-handling.html). Limite tentativas e encaminhe a conferência quando faltar evidência.

Transfira a ideia para emissão de ingressos. Se o segundo aparelho não consegue recuperar a chave guardada pelo primeiro, há um problema de desenho anterior ao banco. Como a venda seria localizada pelo atendente?

---

[A encomenda entregue duas vezes](09%20-%20A%20encomenda%20entregue%20duas%20vezes.md) · [Sumário](Sum%C3%A1rio.md) · [Desfazer sem apagar](11%20-%20Desfazer%20sem%20apagar.md)
