# 19. Uma língua comum para dois programas

O centro de rastreamento recebe o código da carga e o instante em que ela passou pelo portão. Amanhã o porto pode começar a preencher esse mesmo campo com a hora em que um funcionário terminou a conferência. Os dois horários são válidos. O programa do outro lado conseguiria distinguir a mudança?

O contrato precisa especificar tanto o formato quanto o significado. Um consumidor que aceita campos adicionais consegue conviver com melhorias pequenas. Uma mudança de interpretação exige uma versão distinta. A equipe que produz deve manter tempo suficiente para os consumidores antigos migrarem.

O tipo `Saida` descreve apenas os dados atravessando a fronteira. O leitor usa as convenções JSON da Web, exige o tipo conhecido, identidade, carga e data. Uma ausência legítima no banco dá 404 antes dessa leitura. Um valor de outro tipo no campo de data ainda lança uma exceção, que trataremos na política de quarentena.

### Arquivo `aulas/19Ponte.cs`

```csharp
public record Saida(string Id,string Carga,string Tipo,DateTimeOffset Instante);

public sealed class Ponte() : Etapa(19, "aceito", "incompatível")
{
    public static Saida? Ler(string json)
    {
        var msg = JsonSerializer.Deserialize<Saida>(json,JsonSerializerOptions.Web);
        return msg is { Tipo:"saida.v1", Instante:var t } && t != default
            && Pedido.CodigoValido(msg.Carga) && !string.IsNullOrWhiteSpace(msg.Id) ? msg : null;
    }
    public static async Task Sair(Banco db,int hora,string carga)
    {
        Mesa.Exigir(await Reenvio.Reservar(db,new Pedido(hora,carga,"Mar")) == 201,"reserva");
        Mesa.Exigir(await Portaria.Mover(db,new Movimento(carga,1,"patio")) == 204,"entrada");
        Mesa.Exigir(await Portaria.Mover(db,new Movimento(carga,2,"saiu")) == 204,"saída");
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Sair(db,18,"TR18");
        var corpo = await mesa.Http.GetStringAsync("/eventos/TR18:3");
        var dado = Ler(risco ? corpo.Replace("saida.v1","saida.v2") : corpo);
        return dado?.Carga == "TR18" ? "aceito" : "incompatível";
    }
}
```

## O que observar

A prova percorre a agenda, a entrada, a saída e a consulta do evento pelo endereço real. Troque só o tipo. A desserialização continua possível, mas a interpretação é recusada. Testar apenas se o texto vira um objeto deixaria passar esse defeito.

```bash
docker compose run --rm -T dev bash montar aula 19
docker compose run --rm -T dev bash montar erro 19
docker compose run --rm -T dev bash montar aula 19
```

```text
19 OK | aceito | alvo aceito
19 DIVERGIU | incompatível | alvo aceito
19 OK | aceito | alvo aceito
```

Com o atalho, rode `./m aula 19`, depois `./m erro 19` (saída 42) e novamente `./m aula 19`.

## Agora é com você

Que informação precisa acompanhar o exemplo entregue a outra equipe além dos nomes das quatro propriedades?

## Uma forma de conferir

Defina a origem do relógio e o deslocamento UTC, o alcance de unicidade de id, a tolerância a repetição, o significado de carga e o ciclo de versões. Nesta bancada há um dia e um porto. Na expansão, o produtor precisa incluir a origem e o dia na identidade.

[Como evitar o efeito duplicado de uma mensagem](https://learn.microsoft.com/pt-br/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events) · [Onde traduzir entre dois modelos](https://learn.microsoft.com/pt-br/azure/architecture/patterns/anti-corruption-layer)

---

[O aviso que aguarda o próximo turno](18%20-%20O%20aviso%20que%20aguarda%20o%20pr%C3%B3ximo%20turno.md) · [Sumário](Sum%C3%A1rio.md) · [Receber outra vez sem dobrar o efeito](20%20-%20Receber%20outra%20vez%20sem%20dobrar%20o%20efeito.md)
