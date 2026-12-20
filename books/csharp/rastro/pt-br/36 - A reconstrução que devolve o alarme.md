# 36. A reconstrução que devolve o alarme

O diário aponta 9,5 graus e a tabela processada mostra zero. As tabelas têm uma linha cada. O painel de alarmes ficou silencioso. Como descobrir e reparar a diferença sem reescrever o diário?

Uma projeção é uma leitura derivada dos fatos guardados. Se a transformação puder ser repetida e o histórico estiver completo, podemos gerar essa leitura de novo. A garantia depende de conservar os dados e as regras necessárias para refazer cada decisão.

O teste altera apenas a cópia de análise. `Diferencas` faz duas comparações. Primeiro busca linhas da origem que não existem com os mesmos campos no resultado. Depois faz o caminho contrário. A chave de id evita que duas linhas idênticas ocupem a mesma tabela. Para reparar uma carga, apagamos e recriamos a cópia dentro de uma transação.

### Arquivo `aulas/36Reconstrucao.cs`

```csharp
public sealed class Reconstrucao() : Etapa(36, "0,0", "1,1")
{
    public static async Task Reconstruir(Banco db,string carga)
    {
        await using var c=await db.Abrir();
        await using var t=await c.BeginTransactionAsync();
        foreach(var sql in new[]{
            "delete from processado where carga=$1",
            "insert into processado select id,carga,instante,decimos from diario where carga=$1"})
        {
            await using var cmd=Banco.Comando(c,sql,carga);
            await cmd.ExecuteNonQueryAsync();
        }
        await t.CommitAsync();
    }
    public static Task<string> Diferencas(Banco db,string carga) => db.Ler("""
        with a as (select id,carga,instante,decimos from diario where carga=$1),
             b as (select id,carga,instante,decimos from processado where carga=$1)
        select (select count(*) from (table a except table b) x)
            ||','|| (select count(*) from (table b except table a) y)
        """,carga);

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("v36","T36",4,"rio",95));
        await Consumidor.Avancar(db,"T36");
        await db.Mudar("update processado set decimos=0 where id='v36'");
        if(!risco) await Reconstruir(db,"T36");
        return await Diferencas(db,"T36");
    }
}
```

## Na bancada

O número 1 de cada lado identifica uma mudança de conteúdo mesmo sem diferença de contagem. O par de zeros depois do reparo demonstra concordância dos quatro campos projetados. Não comparamos posição nem hora de recepção, que não pertencem a essa projeção. Suspendemos escritores da carga por hipótese. Um reparo com produção ativa exige coordenar as escritas que chegarem durante a cópia.

```bash
docker compose run --rm -T dev bash montar aula 36
docker compose run --rm -T dev bash montar erro 36
docker compose run --rm -T dev bash montar aula 36
```

```text
36 OK | 0,0 | alvo 0,0
36 DIVERGIU | 1,1 | alvo 0,0
36 OK | 0,0 | alvo 0,0
```

Com o atalho, rode `./m aula 36`, depois `./m erro 36` (saída 42) e novamente `./m aula 36`.

## Agora é com você

Se o diário for apagado, a mesma rotina ainda é uma forma de recuperação?

## Uma forma de conferir

Não. A rotina removeria a cópia restante e reconstruiria um conjunto vazio. Verifique a completude da fonte, guarde uma cópia de segurança e compare em uma área separada antes da troca. A recuperação de uma perda física exige outra prova, com restauração do banco e evidência de integridade.

[Quando vale a pena guardar fatos para reconstruir o estado](https://learn.microsoft.com/pt-br/azure/architecture/patterns/event-sourcing) · [O custo de manter uma visão pronta para consulta](https://learn.microsoft.com/pt-br/azure/architecture/patterns/materialized-view)

---

[O atalho que ficou para trás](35%20-%20O%20atalho%20que%20ficou%20para%20tr%C3%A1s.md) · [Sumário](Sum%C3%A1rio.md) · [Uma notícia que vem do portão](37%20-%20Uma%20not%C3%ADcia%20que%20vem%20do%20port%C3%A3o.md)
