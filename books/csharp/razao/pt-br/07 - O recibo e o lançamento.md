# 7. O recibo e o lançamento

O caixa imprimiu um recibo, mas ninguém sabe se o vale foi debitado. Uma impressão pode parecer uma boa notícia para Rita e uma dúvida para quem precisa fechar a feira. Antes de conversar sobre a impressora, vamos resolver o que pode ficar gravado no banco.

## Marque o ponto de corte

Trace três acontecimentos em ordem. Primeiro a criação do recibo. Depois a inclusão da partida. Por fim a confirmação dos dois registros. Interrompa mentalmente o processo depois do primeiro acontecimento. Da próxima vez que abrir o banco, quantos recibos sem venda deveriam existir?

Uma [transação](https://www.postgresql.org/docs/18/tutorial-transactions.html) permite decidir o destino de várias instruções em conjunto. `CommitAsync` confirma o conjunto. `RollbackAsync` desfaz as alterações ainda não confirmadas. Usaremos ambos para produzir o estado observado depois de um corte.

## Programe a interrupção em aulas/07.cs

Na primeira rodada, grave só o recibo. O cenário ruim confirma cedo. O bom desfaz. Em seguida meça a quantidade de recibos sem movimento com uma junção que conserva as linhas da esquerda. O segundo bloco grava uma venda completa, na mesma conexão e dentro de uma única transação.

O `ON CONFLICT` serve aqui para que a segunda rodada consiga seguir mesmo se o recibo já existir. Ainda não use essa conveniência como política de repetição. Vamos verificar a intenção por trás de uma chave no capítulo 9.

```csharp
static partial class Razao
{
    static Task<int> Recibo(NpgsqlConnection db, string chave, long valor) =>
        Alterar(db, "insert into recibo values($1,$2) on conflict(chave) do nothing", chave, valor);
    static Task<int> Compra(NpgsqlConnection db, string chave, long valor) =>
        Alterar(db, "insert into movimento(chave,debito,credito,valor) values($1,2,3,$2)", chave, valor);
    static async Task<long> Orfaos(NpgsqlConnection db) =>
        (long)(await Valor(db, "select count(*) from recibo r left join movimento m using(chave) where m.ordem is null"))!;

    public static async Task Aula07(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        await using (var tx = await db.BeginTransactionAsync())
        {
            await Recibo(db, "cafe", 700);
            if (erro) await tx.CommitAsync();
            else await tx.RollbackAsync();
        }
        var antes = await Orfaos(db);
        Console.WriteLine($"órfãos depois do corte={antes}");
        await using (var tx = await db.BeginTransactionAsync())
        {
            await Recibo(db, "cafe", 700);
            await Compra(db, "cafe", 700);
            await tx.CommitAsync();
        }
        Exigir(antes == 0 && await Orfaos(db) == 0 && await SaldoVale(db) == 300,
            "evitar recibo sem compra");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 07 aula
docker compose run --rm -T dev bash montar 07 erro

./m aula 07
./m erro 07
docker compose run --rm -T dev bash validar 07
```

## Escolha o instante da medição

Logo depois do corte, esperamos zero órfãos. Com confirmação prematura, há um. Depois da venda completa, as duas execuções podem mostrar o mesmo saldo de 300. Um teste que olhasse apenas o fim da história não veria o intervalo em que um processo de conferência poderia encontrar um recibo sem lançamento.

No PostgreSQL, a transação pertence à conexão. Ajudantes que abrem uma conexão nova por conta própria ficariam fora da unidade criada pelo chamador. Esse é o motivo de passarmos `db` para as duas operações.

## O limite da promessa

Se a impressora real já entregou o papel, desfazer comandos no PostgreSQL não recolhe o papel. Adie a confirmação ao cliente até saber o resultado. Para um comprovante assíncrono, registre a intenção de enviá-lo junto da venda e faça a entrega posterior tolerar repetições.

Uma reserva de assento sofre do mesmo problema. O bilhete e a ocupação precisam de uma fronteira clara. Ainda falta outra pergunta. O que acontece se dois atendentes tentarem ocupar o último assento ao mesmo tempo?

---

[Uma linha que já nasce equilibrada](06%20-%20Uma%20linha%20que%20j%C3%A1%20nasce%20equilibrada.md) · [Sumário](Sum%C3%A1rio.md) · [Duas compras disputam o último saldo](08%20-%20Duas%20compras%20disputam%20o%20%C3%BAltimo%20saldo.md)
