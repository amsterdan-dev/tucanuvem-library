# 20. Receber outra vez sem dobrar o efeito

O painel de destino registrou a saída. O remetente não recebeu a confirmação e mandou o aviso outra vez. Qual das duas cópias deve aparecer?

A rede pode duplicar entregas. O efeito local é registrar uma linha por mensagem. Fazemos a identidade da própria mensagem coincidir com a chave da linha de destino. Se houvesse também um saldo para atualizar, a deduplicação e a mudança de saldo teriam de pertencer à mesma transação.

`Receber` guarda o instante em UTC. Uma inserção devolve 1. Se a chave já existe, a escrita devolve zero, o que ainda não permite confirmar a mensagem. Imagine a ficha X:3 de ontem associada à carga X e uma segunda X:3 que descreve Y. Se reconhecermos as duas, o painel continuará mostrando X e o remetente de Y apagará a própria pendência.

Para reconhecer uma repetição, lemos a linha aceita e verificamos carga e instante. O teste muda uma coisa de cada vez, primeiro a carga, depois o instante. Os dois casos precisam interromper o recebimento. Por fim enviamos o original de novo. Ele precisa continuar reconhecível. Guardamos apenas um tipo de saída, `saida.v1`, já validado na entrada. Se houver outros tipos, inclua a versão do contrato na comparação.

Por que a leitura seguinte é suficiente aqui? A chave é estável, os dados aceitos são imutáveis e não removemos linhas do destino. No isolamento padrão do banco, se o outro escritor confirmar a inserção, a próxima consulta já verá o resultado. Se você planeja limpar a tabela, defina antes por quanto tempo um reenvio ainda precisa ser reconhecido.

### Arquivo `aulas/20Destino.cs`

```csharp
public sealed class Destino() : Etapa(20, "1,0", "1,1")
{
    public override string Sql => """
        create table if not exists destino(
            id text primary key, carga text not null, instante timestamptz not null)
        """;
    public static async Task<int> Receber(Banco db, Saida s)
    {
        var instante = s.Instante.UtcDateTime;
        var n = await db.Mudar("insert into destino values($1,$2,$3) on conflict do nothing",
            s.Id,s.Carga,instante);
        if (n == 1) return 1;
        var igual = await db.Ler("""
            select 1 from destino where id=$1 and carga=$2 and instante=$3
            """,s.Id,s.Carga,instante);
        if (igual != "1") throw new InvalidDataException("identidade com outro conteúdo");
        return 0;
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var s = new Saida("X:3","X","saida.v1",DateTimeOffset.UnixEpoch);
        var um = await Receber(mesa.Db,s);
        var dois = await Receber(mesa.Db,s with { Id = risco ? "X:4" : s.Id });
        foreach (var trocada in new[]{s with {Carga="Y"}, s with {Instante=s.Instante.AddSeconds(1)}})
        {
            try
            {
                await Receber(mesa.Db,trocada);
                throw new InvalidOperationException("colisão aceita como repetição");
            }
            catch (InvalidDataException) { /* o aviso será investigado */ }
        }
        Mesa.Exigir(await Receber(mesa.Db,s)==0,"o primeiro aviso mudou");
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

E se o aviso trouxer o mesmo instante escrito com outro fuso? Parta de `s` e passe `s.Instante.ToOffset(TimeSpan.FromHours(-3))` no segundo envio, mantendo a identidade. Que resultado espera?

## Uma forma de conferir

A hora mostrada no relógio muda, mas os dois instantes representam o mesmo momento. O segundo envio deve devolver zero. Já somar uma hora com `AddHours(1)` muda o instante e precisa levar à recusa. Comparar o texto bruto de dois documentos JSON não distinguiria bem essas situações. Restaure o teste ao terminar.

[Conflitos de inserção no PostgreSQL](https://www.postgresql.org/docs/18/sql-insert.html) · [Como evitar o efeito duplicado de uma mensagem](https://learn.microsoft.com/pt-br/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events)

---

[Uma língua comum para dois programas](19%20-%20Uma%20l%C3%ADngua%20comum%20para%20dois%20programas.md) · [Sumário](Sum%C3%A1rio.md) · [A confirmação que nunca voltou](21%20-%20A%20confirma%C3%A7%C3%A3o%20que%20nunca%20voltou.md)
