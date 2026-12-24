# 27. Um lote sai por inteiro

Dois trabalhadores enxergam a mesma pendência. Um começa a removê-la e o outro recebe uma solicitação da mesma carga. A leitura vai desaparecer? Será processada duas vezes?

Queremos retirar o trabalho e registrar seu efeito sob a mesma transação local. O bloqueio de linhas coordena a escolha do lote. Uma chave no resultado evita processar o mesmo id novamente. Se o efeito fosse enviar uma mensagem para um telefone, a transação local sozinha não conseguiria desfazer o envio.

![O trabalhador só termina quando a retirada e o efeito estão confirmados. A reversão permite outra tentativa.](imagens/aula27.png)

O trabalhador só termina quando a retirada e o efeito estão confirmados. A reversão permite outra tentativa.

Siga as partes da instrução. `lote` escolhe até cem pendências para a carga e ignora as que outra transação segura. `retirados` apaga as escolhidas e devolve seus ids. O comando final liga os ids aos dados originais e grava uma cópia com as colunas que o analista precisa. As ligações usam as saídas explícitas de cada operação. Não contamos com uma ordem implícita entre consultas irmãs.

## Quando já existe um resultado

Uma tentativa repetida, depois de uma confirmação bem-sucedida, não encontra mais a tarefa. Agora imagine outro cenário. A tarefa ainda está na fila e, no lugar onde vamos gravar 95 décimos, alguém já escreveu 45 com a mesma chave. O que significaria encerrar a tarefa com sucesso?

Ignorar a colisão durante a inserção confirmaria a remoção da fila e conservaria o resultado errado. A prova cria essa situação na carga D27. Antes da tarefa em conflito, inclui uma leitura válida de 50 décimos, identificada por `par`. Ao encontrar a chave repetida em `processado`, o banco interrompe a escrita. O cliente recebe 409 e o descarte da transação desfaz a retirada. Conferimos a pendência ao lado da linha de 45. A tarefa `par` também precisa continuar na fila, sem efeito em `processado`. Se ela tivesse saído, a operação teria aceitado parte do lote. Removemos apenas o resultado falso que a prova plantou e processamos de novo. Exigimos duas tarefas concluídas, com 50 e 95 décimos, ambas fora da fila. Uma operação real teria de investigar a origem dos dois valores antes de decidir qual substituir.

Esta política interrompe o lote inteiro quando encontra a inconsistência. Uma tarefa ruim pode atrasar outras. Se esse custo for inaceitável, uma alternativa é separar a tarefa em conflito para investigação, conservar a prova da colisão e registrar a decisão na mesma transação. O exemplo não tenta consertar uma leitura ambígua sozinho.

### Arquivo `aulas/27Consumidor.cs`

```csharp
public sealed class ConflitoDeLote(Exception causa)
    : InvalidOperationException("há efeito anterior para uma tarefa pendente",causa) { }

public sealed class Consumidor() : Etapa(27, "1,0", "0,1")
{
    public override string Sql => """
        create table if not exists processado(
          id text primary key,carga text not null,instante timestamptz not null,decimos int not null)
        """;
    public static async Task<int> Avancar(Banco db,string carga,bool interromper=false)
    {
        await using var c=await db.Abrir();
        await using var tx=await c.BeginTransactionAsync();
        await using var cmd=Banco.Comando(c,"""
            with lote as (
              select p.id from pendente p join diario d using(id)
              where carga=$1 order by numero limit 100 for update of p skip locked
            ), retirados as (
              delete from pendente where id in (select id from lote) returning id
            )
            insert into processado select id,carga,instante,decimos
            from retirados join diario using(id)
            """,carga);
        int n;
        try { n=await cmd.ExecuteNonQueryAsync(); }
        catch (PostgresException e) when (e.SqlState==PostgresErrorCodes.UniqueViolation
            && e.ConstraintName=="processado_pkey")
        {
            throw new ConflitoDeLote(e);
        }
        if (interromper) return 0;
        await tx.CommitAsync();
        return n;
    }
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapPost("/processar/{carga}",async Task<IResult> (string carga) =>
        {
            try { return Results.Ok(await Avancar(db,carga)); }
            catch (ConflitoDeLote) { return Results.Conflict(); }
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        Mesa.Exigir(await Diario.Gravar(db,Relogio.Marco("par","D27",834,"via",50))==201,
            "faltou a vizinha do lote");
        Mesa.Exigir(await Diario.Gravar(db,Relogio.Marco("dif","D27",835,"via",95))==201,
            "faltou a leitura em conflito");
        await db.Mudar("""
            insert into processado select id,carga,instante,45 from diario where id='dif'
            """);
        Mesa.Exigir(await mesa.Post("/processar/D27",new {})==409,"conflito oculto no lote");
        Mesa.Exigir(await db.Ler("""
            select count(*) from pendente join processado using(id)
            where id='dif' and decimos=45
            """)=="1","conflito consumiu a pendência");
        Mesa.Exigir(await db.Ler("""
            select count(*) from pendente p left join processado r using(id)
            where p.id='par' and r.id is null
            """)=="1","a tarefa vizinha escapou do lote");
        await db.Mudar("delete from processado where id='dif'");
        Mesa.Exigir(await Avancar(db,"D27")==2,"recuperação do lote");
        Mesa.Exigir(await db.Ler("""
            select count(*) from processado r left join pendente p using(id)
            where r.carga='D27' and p.id is null
              and (r.id,r.decimos) in (('par',50),('dif',95))
            """)=="2","efeitos do lote recuperado");

        await Diario.Gravar(db,Relogio.Marco("q27","T27",835,"via",95));
        await using (var c=await db.Abrir())
        {
            await using var t=await c.BeginTransactionAsync();
            await using var cmd=Banco.Comando(c,"select id from pendente where id='q27' for update");
            Mesa.Exigir((string?)await cmd.ExecuteScalarAsync()=="q27","primeiro trabalhador");
            Mesa.Exigir(await Avancar(db,"T27")==0,"pulou a pendência bloqueada");
        }
        await Avancar(db,"T27",risco);
        var n=await db.Ler("select count(*) from processado where id='q27'");
        var p=await db.Ler("select count(*) from pendente where id='q27'");
        return $"{n},{p}";
    }
}
```

## O que observar

Para enxergar uma disputa de verdade, uma sessão segura a pendência com `for update`. Outra tenta processá-la enquanto a primeira ainda mantém o bloqueio e precisa devolver zero sem esperar. Ao sair do primeiro bloco liberamos a pendência. Só então fazemos a tentativa que pode ser interrompida. A versão interrompida retorna antes da confirmação. O descarte da transação deixa zero efeitos e uma tarefa recuperável. Quando tudo termina, há um efeito e nenhuma pendência. A rota expõe uma execução de lote sob demanda. Para operar continuamente, um trabalhador precisa chamá-la ou compartilhar a função e regular a frequência.

```bash
docker compose run --rm -T dev bash montar aula 27
docker compose run --rm -T dev bash montar erro 27
docker compose run --rm -T dev bash montar aula 27
```

```text
27 OK | 1,0 | alvo 1,0
27 DIVERGIU | 0,1 | alvo 1,0
27 OK | 1,0 | alvo 1,0
```

Com o atalho, rode `./m aula 27`, depois `./m erro 27` (saída 42) e novamente `./m aula 27`.

## Agora é com você

Se a rota responder zero, você pode encerrar o plantão com certeza de fila vazia?

## Uma forma de conferir

Ainda pode haver linhas bloqueadas por outro trabalhador. Nesta transação, cada tarefa retirada e confirmada gera um efeito. Uma colisão desfaz a retirada do lote inteiro. Um zero indica que esta execução não confirmou efeitos, mesmo que ainda haja tarefas na fila. Compare o conjunto de pendências após as transações e verifique o atraso da mais antiga. Uma contagem instantânea depende da atividade concorrente.

[O efeito de SKIP LOCKED](https://www.postgresql.org/docs/18/sql-select.html) · [Bloqueios de linha e isolamento](https://www.postgresql.org/docs/18/explicit-locking.html) · [Como comandos de escrita se comunicam por RETURNING](https://www.postgresql.org/docs/18/queries-with.html)

---

[A obrigação nasce junto da leitura](26%20-%20A%20obriga%C3%A7%C3%A3o%20nasce%20junto%20da%20leitura.md) · [Sumário](Sum%C3%A1rio.md) · [Quando a temperatura cruza a linha](28%20-%20Quando%20a%20temperatura%20cruza%20a%20linha.md)
