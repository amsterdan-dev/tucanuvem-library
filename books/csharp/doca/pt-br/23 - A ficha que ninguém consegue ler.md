# 23. A ficha que ninguém consegue ler

Uma mensagem vem sem o tipo de saída. Tentar novamente a cada segundo pode atrasar todas as outras entregas sem melhorar a chance dessa dar certo.

Recusar definitivamente e desistir temporariamente são decisões diferentes. Um formato desconhecido pede investigação do contrato. Uma conexão indisponível pede intervalo e nova tentativa. Nosso exercício mantém o corpo, conta falhas de leitura e tira a ficha de circulação automática ao chegar a três.

`Entrega.Enviar` só lê fichas ativas. Uma mensagem vazia como `{}` é JSON válido, mas não descreve uma saída. Uma lista onde deveria haver uma data também é JSON válido. No primeiro caso, o leitor não encontra o contrato e a entrega sinaliza `InvalidDataException`. No segundo, a conversão lança `JsonException`. Uma identidade trocada ou reaproveitada para outro fato também impede a confirmação.

`Tentar` conta essas duas classes de erro e preserva a ficha para investigação. Se a conexão com o PostgreSQL cair, a exceção atravessa o método. Classificar uma indisponibilidade do banco como defeito de todas as mensagens esvaziaria a fila justamente quando precisamos preservá-la.

### Arquivo `aulas/23Quarentena.cs`

```csharp
public sealed class Quarentena() : Etapa(23, "3,0", "2,1")
{
    public static async Task Tentar(Banco db, string id)
    {
        try
        {
            await Entrega.Enviar(db,id,false);
            return;
        }
        catch (JsonException) { /* tipo ilegível */ }
        catch (InvalidDataException) { /* corpo ou identidade incompatível */ }
        await db.Mudar("""
            update caixa set tentativas=tentativas+1
            where id=$1 and tentativas<3 and not entregue
            """,id);
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await db.Mudar("""
            insert into caixa(id,corpo) values
            ('veneno','{}'),
            ('venenoB','{"tipo":"saida.v1","id":"venenoB","carga":"B23","instante":"2026-12-20T03:00:00Z"}')
            """);
        Task<string> Proxima() => db.Ler(Disparador.Proxima,"veneno%");
        Mesa.Exigir(await Proxima()=="veneno","primeira ficha");
        await db.Mudar("""
            insert into caixa(id,corpo) values ('tipo','{"instante":[]}')
            """);
        await Tentar(db,"tipo");
        Mesa.Exigir(await db.Ler("select tentativas from caixa where id='tipo'")=="1","tipo incompatível");
        await db.Mudar("""
            insert into caixa(id,corpo) values
            ('outra','{"tipo":"saida.v1","id":"erro","carga":"A","instante":"2026-12-20T03:00:00Z"}'),
            ('colisao','{"tipo":"saida.v1","id":"colisao","carga":"A","instante":"2026-12-20T03:00:00Z"}');
            insert into destino values ('colisao','B','2026-12-20T03:00:00Z')
            """);
        await Tentar(db,"outra");
        await Tentar(db,"colisao");
        Mesa.Exigir(await db.Ler("""
            select count(*) from caixa where id in ('outra','colisao')
            and not entregue and tentativas=1
            """)=="2","confirmação indevida de identidade");
        Mesa.Exigir(await db.Ler("select count(*) from destino where id='erro'")=="0",
            "efeito da ficha trocada");
        for (var i=0; i<(risco?2:6); i++) await Tentar(db,"veneno");
        var vezes = await db.Ler("select tentativas from caixa where id='veneno' and not entregue");
        var proxima = await Proxima();
        Mesa.Exigir(proxima is "veneno" or "venenoB","a fila ficou vazia");
        if (proxima == "venenoB")
        {
            await Tentar(db,proxima);
            Mesa.Exigir(await db.Ler("""
                select count(*) from caixa join destino using(id)
                where id='venenoB' and entregue and carga='B23'
                """)=="1" && await Proxima()=="-","a próxima ficha não foi entregue");
        }
        return $"{vezes},{(proxima == "veneno" ? 1 : 0)}";
    }
}
```

## O que observar

A ficha `outra` contém o identificador `erro`. O ensaio verifica que nenhum efeito com esse código nasceu. Na ficha `colisao` o destino já vinculou a chave à carga B, enquanto o novo aviso descreve A. As duas obrigações precisam continuar em aberto, cada uma com uma tentativa registrada.

O ensaio oferece seis oportunidades à ficha `veneno`, cujo corpo não descreve uma saída. O primeiro número é o contador de tentativas. Para obter o segundo, usamos o seletor do capítulo anterior com `veneno%`. Ele procura entre a ficha defeituosa e `venenoB`, que contém um aviso válido. Antes de começar, a primeira precisa ser `veneno`.

Com duas falhas, a ficha inicial ainda vem primeiro, o que imprime `2,1`. Depois da terceira, o contador para de subir e o seletor devolve `venenoB`. Exigimos seu efeito no destino, sua confirmação e a ausência de outra ficha elegível nesse recorte. Só então aceitamos `3,0`. Em uma cópia, retire `and tentativas<3` apenas de `Disparador.Proxima`. Por que agora aparece `3,1` mesmo que o envio respeite o limite? Reponha o filtro e repita.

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
