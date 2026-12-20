# 36. A reconstrução que devolve o alarme

O diário aponta 9,5 graus e a tabela processada mostra zero. As tabelas têm uma linha cada. O painel de alarmes ficou silencioso. Como descobrir e reparar a diferença sem reescrever o diário?

Uma projeção é uma leitura derivada dos fatos guardados. Se a transformação puder ser repetida e o histórico estiver completo, podemos gerar essa leitura de novo. A garantia depende de conservar os dados e as regras necessárias para refazer cada decisão.

A leitura de 95 décimos precisa entrar e acender o alarme antes de criarmos o defeito. Só então trocamos 95 por zero na cópia. Espere o painel passar a `normal`. A conferência percorre dois caminhos. Falta na análise a linha com 95 e sobra uma com zero. É por isso que `1,1` pode representar um único registro alterado. Se a carga nunca tivesse entrado, duas tabelas vazias também dariam `0,0`.

## Antes de apagar qualquer coisa

Primeiro preservamos o material de origem. Se existir na análise um identificador que o diário já não contém para aquela carga, recusamos o reparo com `fonte incompleta`. Pode ter havido limpeza legítima ou corrupção na cópia. Ainda não sabemos qual, por isso não apagamos a única evidência disponível. Se houver uma ficha na fila, a mensagem é `lote pendente`. O consumidor deve terminar seu trabalho antes que a reconstrução tente refazê-lo.

A prova começa antecipando o reparo de propósito. O programa precisa recusá-lo e deixar uma tarefa que o consumidor consiga concluir. No caminho de correção, a transação reúne a verificação, a remoção e a nova gravação. `LOCK TABLE` impede que outra sessão modifique as três tabelas no meio do procedimento. Com `NOWAIT`, se já houver uma trava incompatível, o banco recusa o pedido imediatamente. Essa falha interrompe a operação antes de qualquer exclusão.

### Arquivo `aulas/36Reconstrucao.cs`

```csharp
public sealed class Reconstrucao() : Etapa(36, "0,0", "1,1")
{
    public static async Task Reconstruir(Banco db,string carga)
    {
        await using var c=await db.Abrir();
        await using var t=await c.BeginTransactionAsync();
        await using var trava=Banco.Comando(c,"""
            lock table diario,pendente,processado in share row exclusive mode nowait
            """);
        await trava.ExecuteNonQueryAsync();
        await using var verificar=Banco.Comando(c,"""
            select case
              when exists (
                select from processado p where p.carga=$1 and not exists (
                  select from diario d where d.id=p.id and d.carga=p.carga))
                then 'fonte incompleta'
              when exists (select from pendente join diario using(id) where carga=$1)
                then 'lote pendente'
              else 'pronto' end
            """,carga);
        var estado=(string?)await verificar.ExecuteScalarAsync();
        if(estado!="pronto") throw new InvalidOperationException(estado);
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
        Mesa.Exigir(await Diario.Gravar(db,Relogio.Marco("v36","T36",4,"rio",95))==201,
            "faltou a medição de controle");
        try
        {
            await Reconstruir(db,"T36");
            throw new InvalidOperationException("reparo aceitou lote pendente");
        }
        catch (InvalidOperationException e) when (e.Message=="lote pendente") { }
        Mesa.Exigir(await Consumidor.Avancar(db,"T36")==1,"faltou consumir o lote");
        Mesa.Exigir(await Diferencas(db,"T36")=="0,0","controle antes do defeito");
        Task<string> Painel() => mesa.Http.GetStringAsync("/alertas/T36");
        Mesa.Exigir(await Painel()=="alarme","alarme inicial");
        await db.Mudar("update processado set decimos=0 where id='v36'");
        Mesa.Exigir(await Diferencas(db,"T36")=="1,1","faltou alterar a projeção");
        Mesa.Exigir(await Painel()=="normal","o defeito deveria ocultar o alarme");
        if(!risco) await Reconstruir(db,"T36");
        var fim=await Painel();
        Console.WriteLine($"painel: alarme -> normal -> {fim}");
        Mesa.Exigir(fim==(risco?"normal":"alarme"),"painel após o reparo");
        return await Diferencas(db,"T36");
    }
}
```

## Na bancada

Leia a sequência impressa pelo painel. No controle temos `alarme → normal → alarme`. Com o reparo omitido, o último valor permanece `normal`. Confira a tela e a comparação das quatro colunas. Posição e hora de chegada não fazem parte dessa projeção.

A trava vale para as tabelas inteiras, inclusive outras cargas. Para um reparo raro em uma bancada pequena essa simplicidade ajuda. Em uma operação com escritas contínuas, estime quanto trabalho ficará na fila. Uma alternativa é reconstruir ao lado, guardar as mudanças que chegam durante a leitura, aplicá-las à nova versão e encurtar a pausa para a troca.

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

Se a cópia ainda tiver registros sem origem, a verificação interrompe o reparo e preserva esses dados. Mas se alguém apagar o mesmo trecho nas duas tabelas, a comparação já não tem como apontar a falta. Uma cópia externa, uma contagem independente ou um manifesto de ingestão podem revelar essa perda. Para recuperar a informação será preciso restaurar uma fonte confiável e conferir a cobertura antes de substituir a análise.

[Quando vale a pena guardar fatos para reconstruir o estado](https://learn.microsoft.com/pt-br/azure/architecture/patterns/event-sourcing) · [O custo de manter uma visão pronta para consulta](https://learn.microsoft.com/pt-br/azure/architecture/patterns/materialized-view)

[Modos de bloqueio de tabelas no PostgreSQL](https://www.postgresql.org/docs/18/explicit-locking.html)

---

[O atalho que ficou para trás](35%20-%20O%20atalho%20que%20ficou%20para%20tr%C3%A1s.md) · [Sumário](Sum%C3%A1rio.md) · [Uma notícia que vem do portão](37%20-%20Uma%20not%C3%ADcia%20que%20vem%20do%20port%C3%A3o.md)
