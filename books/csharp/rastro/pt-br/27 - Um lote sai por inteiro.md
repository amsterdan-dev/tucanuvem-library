# 27. Um lote sai por inteiro

Dois trabalhadores enxergam a mesma pendência. Um começa a removê-la e o outro recebe uma solicitação da mesma carga. A leitura vai desaparecer? Será processada duas vezes?

Queremos retirar o trabalho e registrar seu efeito sob a mesma transação local. O bloqueio de linhas coordena a escolha do lote. Uma chave no resultado evita processar o mesmo id novamente. Se o efeito fosse enviar uma mensagem para um telefone, a transação local sozinha não conseguiria desfazer o envio.

![O trabalhador só termina quando a retirada e o efeito estão confirmados. A reversão permite outra tentativa.](imagens/aula27.png)

O trabalhador só termina quando a retirada e o efeito estão confirmados. A reversão permite outra tentativa.

Siga as partes da instrução. `lote` escolhe até cem pendências para a carga e ignora as que outra transação segura. `retirados` apaga as escolhidas e devolve seus ids. O comando final liga os ids aos dados originais e grava uma cópia com as colunas que o analista precisa. As ligações usam as saídas explícitas de cada operação. Não contamos com uma ordem implícita entre consultas irmãs.

### Arquivo `aulas/27Consumidor.cs`

```csharp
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
            from retirados join diario using(id) on conflict do nothing
            """,carga);
        int n=await cmd.ExecuteNonQueryAsync();
        if (interromper) return 0;
        await tx.CommitAsync();
        return n;
    }
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapPost("/processar/{carga}",(string carga) => Avancar(db,carga));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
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

Ainda pode haver linhas bloqueadas por outro trabalhador. E o número retornado conta novas inserções, não necessariamente todas as pendências removidas. Compare o conjunto de pendências após as transações e verifique o atraso da mais antiga. Uma contagem instantânea depende da atividade concorrente.

[O efeito de SKIP LOCKED](https://www.postgresql.org/docs/18/sql-select.html) · [Bloqueios de linha e isolamento](https://www.postgresql.org/docs/18/explicit-locking.html) · [Como comandos de escrita se comunicam por RETURNING](https://www.postgresql.org/docs/18/queries-with.html)

---

[A obrigação nasce junto da leitura](26%20-%20A%20obriga%C3%A7%C3%A3o%20nasce%20junto%20da%20leitura.md) · [Sumário](Sum%C3%A1rio.md) · [Quando a temperatura cruza a linha](28%20-%20Quando%20a%20temperatura%20cruza%20a%20linha.md)
