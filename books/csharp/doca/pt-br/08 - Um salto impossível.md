# 8. Um salto impossível

A atendente reconheceu o caminhão e quase marcou a saída antes de confirmar a entrada. O caixa cobraria permanência de um veículo que nunca apareceu no pátio.

O quadro tem uma situação atual e um conjunto de mudanças permitidas. Esse pequeno modelo é uma máquina de estados. A pergunta central é se a passagem de uma situação para outra faz sentido, independente de banco ou tela. Um campo booleano para cada marco permitiria combinações difíceis de justificar.

![Cada seta é uma mudança permitida. A ausência de uma seta direta entre a reserva e a saída é uma regra.](imagens/aula08.png)

Cada seta é uma mudança permitida. A ausência de uma seta direta entre a reserva e a saída é uma regra.

`Fluxo.Permite` compara o par inteiro. Somente uma reserva pode entrar ou ser cancelada. Somente uma carga no pátio pode sair. O último braço fecha o conjunto diante de um valor desconhecido. Uma função pura facilita percorrer os pares possíveis, mas não assegura que o estado permaneça igual até a escrita.

### Arquivo `aulas/08Passagem.cs`

```csharp
public static class Fluxo
{
    public static bool Permite(string de, string para) => (de, para) switch
    {
        ("reservada", "patio" or "cancelada") => true,
        ("patio", "saiu") => true,
        _ => false
    };
}

public sealed class Passagem() : Etapa(8, "recusada", "saiu")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var de = risco ? "patio" : "reservada";
        return Task.FromResult(Fluxo.Permite(de,"saiu") ? "saiu" : "recusada");
    }
}
```

## Na bancada

A prova pede saída de quem tem só uma reserva. Ao trocar a origem para pátio, a mesma solicitação torna-se válida. Se o código aceitar os dois casos, procure uma condição que verifica apenas o destino. Se recusar os dois, confira se a grafia enviada coincide com a interna.

```bash
docker compose run --rm -T dev bash montar aula 08
docker compose run --rm -T dev bash montar erro 08
docker compose run --rm -T dev bash montar aula 08
```

```text
08 OK | recusada | alvo recusada
08 DIVERGIU | saiu | alvo recusada
08 OK | recusada | alvo recusada
```

Com o atalho, rode `./m aula 08`, depois `./m erro 08` (saída 42) e novamente `./m aula 08`.

## Agora é com você

Quantos pares existem entre os quatro estados, incluindo repetições? Faça uma tabela e conte quantos devem ser aceitos.

## Uma forma de conferir

Há dezesseis pares e três permissões. Nenhum caminho sai de cancelada ou saiu. Se o produto quiser corrigir uma saída indevida, um procedimento que registre autor e motivo preserva mais informação que reabrir a seta para qualquer operador.

[Como a Microsoft separa núcleo e infraestrutura](https://learn.microsoft.com/pt-br/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)

---

[A última fração de minuto](07%20-%20A%20%C3%BAltima%20fra%C3%A7%C3%A3o%20de%20minuto.md) · [Sumário](Sum%C3%A1rio.md) · [O segundo clique da portaria](09%20-%20O%20segundo%20clique%20da%20portaria.md)
