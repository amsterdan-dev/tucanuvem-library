# 23. A ficha que ninguém consegue ler

Uma mensagem vem sem o tipo de saída. Tentar novamente a cada segundo pode atrasar todas as outras entregas sem melhorar a chance dessa dar certo.

Recusar definitivamente e desistir temporariamente são decisões diferentes. Um formato desconhecido pede investigação do contrato. Uma conexão indisponível pede intervalo e nova tentativa. Nosso exercício mantém o corpo, conta falhas de leitura e tira a ficha de circulação automática ao chegar a três.

`Tentar` seleciona uma mensagem ativa. Um corpo incompleto gera retorno nulo do tradutor. O banco rejeita JSON malformado na gravação. Um corpo válido com uma lista no lugar do instante chega ao leitor, mas dispara `JsonException` por incompatibilidade de tipo. Exercitamos os dois caminhos com mensagens diferentes. A atualização limita o contador mesmo diante de duas tentativas sobrepostas. Outros erros continuam visíveis ao chamador. Não tratamos qualquer exceção como mensagem inválida.

### Arquivo `aulas/23Quarentena.cs`

```csharp
public sealed class Quarentena() : Etapa(23, "3,0", "2,1")
{
    public static async Task Tentar(Banco db, string id)
    {
        var corpo = await db.Ler("""
            select corpo::text from caixa where id=$1 and tentativas<3 and not entregue
            """,id);
        if (corpo == "-") return;
        try
        {
            if (Ponte.Ler(corpo) != null)
            {
                await Entrega.Enviar(db,id,false);
                return;
            }
        }
        catch (JsonException) { /* formato ilegível */ }
        await db.Mudar("""
            update caixa set tentativas=tentativas+1
            where id=$1 and tentativas<3 and not entregue
            """,id);
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await db.Mudar("insert into caixa(id,corpo) values ('veneno','{}')");
        await db.Mudar("""
            insert into caixa(id,corpo) values ('tipo','{"instante":[]}')
            """);
        await Tentar(db,"tipo");
        Mesa.Exigir(await db.Ler("select tentativas from caixa where id='tipo'")=="1","tipo incompatível");
        for (var i=0; i<(risco?2:6); i++) await Tentar(db,"veneno");
        return await db.Ler("""
            select tentativas || ',' || case when tentativas < 3 then 1 else 0 end
            from caixa where id='veneno'
            """);
    }
}
```

## O que observar

O ensaio oferece seis oportunidades à mesma ficha. A partir da terceira falha não há nova leitura elegível. O primeiro número é o contador e o segundo indica elegibilidade pelo limite. Com apenas duas tentativas a ficha permanece na fila. O seletor de laboratório do capítulo anterior precisaria incluir esse limite antes de ser usado aqui.

```bash
docker compose run --rm -T dev bash montar aula 23
docker compose run --rm -T dev bash montar erro 23
docker compose run --rm -T dev bash montar aula 23
```

```text
23 OK | 3,0 | alvo 3,0
23 DIVERGIU | 2,1 | alvo 3,0
23 OK | 3,0 | alvo 3,0
```

Com o atalho, rode `./m aula 23`, depois `./m erro 23` (saída 42) e novamente `./m aula 23`.

## Agora é com você

Como reinserir uma ficha depois de corrigir o leitor da versão nova?

## Uma forma de conferir

Registre quem autorizou a volta e mantenha o erro anterior para investigação. Reinicie a contagem apenas para a ficha afetada e preserve a identidade do evento. Se a causa exigir mudar o fato original, defina um evento de correção com sua própria identidade.

[Como evitar o efeito duplicado de uma mensagem](https://learn.microsoft.com/pt-br/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events) · [Quando interromper chamadas a uma dependência](https://learn.microsoft.com/pt-br/azure/architecture/patterns/circuit-breaker)

---

[Duas mãos na mesma fila](22%20-%20Duas%20m%C3%A3os%20na%20mesma%20fila.md) · [Sumário](Sum%C3%A1rio.md) · [O preço atravessa uma fronteira](24%20-%20O%20pre%C3%A7o%20atravessa%20uma%20fronteira.md)
