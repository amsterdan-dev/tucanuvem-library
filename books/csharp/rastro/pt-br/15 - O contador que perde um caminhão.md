# 15. O contador que perde um caminhão

Duas mesas leem zero entradas. Cada uma vê chegar um caminhão e grava um. No fim do expediente há duas fichas e um veículo no total.

O problema aparece quando uma decisão usa uma leitura que já deixou de representar a realidade. Para reproduzi-lo, vamos controlar a ordem das operações. As duas leituras acontecem antes das duas escritas. Não precisamos acertar o instante de uma corrida por sorte.

A versão defeituosa calcula o próximo valor no C# e manda substituir o contador. São dois comandos para gravar 1. No outro caminho, `n=n+1` manda o banco calcular a expressão durante a atualização da linha. Mesmo usando conexões independentes para os comandos, o segundo incremento parte do valor atualizado.

### Arquivo `aulas/15Concorrencia.cs`

```csharp
public sealed class Concorrencia() : Etapa(15, "2", "1")
{
    public override string Sql =>
        "create table if not exists contagem(carga text primary key,n int not null)";

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await db.Mudar("insert into contagem values('A',0)");
        var a=int.Parse(await db.Ler("select n from contagem where carga='A'"));
        var b=int.Parse(await db.Ler("select n from contagem where carga='A'"));
        foreach(var antigo in new[]{a,b})
        {
            if(risco) await db.Mudar("update contagem set n=$1 where carga='A'",antigo+1);
            else await db.Mudar("update contagem set n=n+1 where carga='A'");
        }
        return await db.Ler("select n from contagem where carga='A'");
    }
}
```

## O que observar

O resultado 2 preserva as duas contribuições. Isso não garante que uma entrega repetida não contribua duas vezes. Uma atualização atômica resolve a perda por substituição. A repetição indevida precisa de um acordo de identidade como o do diário.

```bash
docker compose run --rm -T dev bash montar aula 15
docker compose run --rm -T dev bash montar erro 15
docker compose run --rm -T dev bash montar aula 15
```

```text
15 OK | 2 | alvo 2
15 DIVERGIU | 1 | alvo 2
15 OK | 2 | alvo 2
```

Com o atalho, rode `./m aula 15`, depois `./m erro 15` (saída 42) e novamente `./m aula 15`.

## Agora é com você

E se o limite do pátio for dez e as duas mesas virem nove? Basta incrementar sem perder valores?

## Uma forma de conferir

Não. Uma escrita condicional pode incluir `where n < 10` e conferir quantas linhas foram atualizadas. Um único posto vence a última vaga. Se o limite somar veículos de várias linhas, identifique um ponto de coordenação ou uma estratégia de isolamento adequada a essa regra mais ampla.

[O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html) · [Bloqueios de linha e isolamento](https://www.postgresql.org/docs/18/explicit-locking.html)

---

[O recomeço que conta duas vezes](14%20-%20O%20recome%C3%A7o%20que%20conta%20duas%20vezes.md) · [Sumário](Sum%C3%A1rio.md) · [Duas fotografias do mesmo turno](16%20-%20Duas%20fotografias%20do%20mesmo%20turno.md)
