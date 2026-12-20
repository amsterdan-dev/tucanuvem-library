# 20. Receber outra vez sem dobrar o efeito

O painel de destino registrou a saída. O remetente não recebeu a confirmação e mandou o aviso outra vez. Qual das duas cópias deve aparecer?

A rede pode duplicar entregas. O efeito local é registrar uma linha por mensagem. Fazemos a identidade da própria mensagem coincidir com a chave da linha de destino. Se houvesse também um saldo para atualizar, a deduplicação e a mudança de saldo teriam de pertencer à mesma transação.

`Receber` transforma o instante recebido em UTC e delega a disputa à chave primária. A primeira tentativa retorna uma linha. A repetição retorna zero. Ambas podem ser reconhecidas pelo remetente. Este receptor pressupõe que o emissor nunca reutiliza uma identidade com outro corpo.

### Arquivo `aulas/20Destino.cs`

```csharp
public sealed class Destino() : Etapa(20, "1,0", "1,1")
{
    public override string Sql => """
        create table if not exists destino(
            id text primary key, carga text not null, instante timestamptz not null)
        """;
    public static Task<int> Receber(Banco db, Saida s) =>
        db.Mudar("insert into destino values($1,$2,$3) on conflict do nothing",
            s.Id,s.Carga,s.Instante.UtcDateTime);

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var s = new Saida("X:3","X","saida.v1",DateTimeOffset.UnixEpoch);
        var um = await Receber(mesa.Db,s);
        var dois = await Receber(mesa.Db,s with { Id = risco ? "X:4" : s.Id });
        return $"{um},{dois}";
    }
}
```

## Na bancada

A contraprova gera uma identidade nova para o mesmo conteúdo e obtém duas inserções. Criar um identificador aleatório em cada tentativa produziria o mesmo problema. Persistir a identidade na origem é o que permite reconhecer o reenvio.

```bash
docker compose run --rm -T dev bash montar aula 20
docker compose run --rm -T dev bash montar erro 20
docker compose run --rm -T dev bash montar aula 20
```

```text
20 OK | 1,0 | alvo 1,0
20 DIVERGIU | 1,1 | alvo 1,0
20 OK | 1,0 | alvo 1,0
```

Com o atalho, rode `./m aula 20`, depois `./m erro 20` (saída 42) e novamente `./m aula 20`.

## Agora é com você

Como detectar uma mesma identidade com duas cargas diferentes sem descartar a prova do conflito?

## Uma forma de conferir

Após a colisão, compare os campos relevantes com a linha já aceita. Guarde a divergência em uma área de investigação e não substitua a primeira linha. Uma representação canônica ajuda quando você compara um resumo de conteúdo. A ordem das propriedades JSON sozinha não deveria alterar o resultado.

[Conflitos de inserção no PostgreSQL](https://www.postgresql.org/docs/18/sql-insert.html) · [Como evitar o efeito duplicado de uma mensagem](https://learn.microsoft.com/pt-br/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events)

---

[Uma língua comum para dois programas](19%20-%20Uma%20l%C3%ADngua%20comum%20para%20dois%20programas.md) · [Sumário](Sum%C3%A1rio.md) · [A confirmação que nunca voltou](21%20-%20A%20confirma%C3%A7%C3%A3o%20que%20nunca%20voltou.md)
