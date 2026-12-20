# 31. Costurar duas pontas de uma investigação

A portaria anotou uma saída às 23h e o financeiro diz que não recebeu nada. Dez operações ocorreram no mesmo segundo. Por qual delas começar?

O identificador do evento reconhece um fato do negócio ao longo de várias entregas. Um rastro de execução descreve o trabalho de uma tentativa e as operações chamadas por ela. Em .NET uma atividade mede um trecho. Duas atividades podem pertencer à mesma investigação sem compartilhar o mesmo identificador de trecho.

Criamos um ouvinte para que a fonte produza atividades. Capturamos o contexto do turno e encerramos a primeira atividade antes de iniciar o consumidor. Isso evita que a relação apareça apenas por as duas chamadas usarem o mesmo contexto de execução. Na fronteira real, levaríamos esse valor em metadados da mensagem.

### Arquivo `aulas/31Rastreio.cs`

```csharp
public sealed class Rastreio() : Etapa(31, "ligada", "solta")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        using var fonte = new ActivitySource("Doca.Fatura");
        using var escuta = new ActivityListener
        {
            ShouldListenTo = s => s == fonte,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(escuta);
        using var pai = fonte.StartActivity("turno")!;
        var elo = pai.Id;
        pai.Stop();
        ActivityContext.TryParse(risco ? null : elo,null,out var recebido);
        using var filho = fonte.StartActivity("emitir",ActivityKind.Consumer,recebido)!;
        return Task.FromResult(filho.TraceId == pai.TraceId && filho.ParentSpanId == pai.SpanId
            ? "ligada" : "solta");
    }
}
```

## O que observar

Compare o identificador do rastro e o pai do segundo trecho. Sem a informação transportada, a emissão abre outra investigação. A experiência fica em memória e não envia dados a um coletor. Um rastro incompleto também pode ser efeito de amostragem. Preserve o identificador de negócio para conciliar os registros mesmo sem telemetria.

```bash
docker compose run --rm -T dev bash montar aula 31
docker compose run --rm -T dev bash montar erro 31
docker compose run --rm -T dev bash montar aula 31
```

```text
31 OK | ligada | alvo ligada
31 DIVERGIU | solta | alvo ligada
31 OK | ligada | alvo ligada
```

Com o atalho, rode `./m aula 31`, depois `./m erro 31` (saída 42) e novamente `./m aula 31`.

## Agora é com você

O que faria se uma única emissão resumisse cem saídas diferentes?

## Uma forma de conferir

Use uma atividade própria para o lote e ligações para contextos de origem relevantes. Um único pai escolhido ao acaso sugeriria uma causa privilegiada. Guarde contagem e referências operacionais, sem copiar credenciais nem nomes pessoais para atributos.

[Como ligar atividades no .NET](https://learn.microsoft.com/pt-br/dotnet/core/diagnostics/distributed-tracing-instrumentation-walkthroughs)

---

[O banco entrou na regra de preço](30%20-%20O%20banco%20entrou%20na%20regra%20de%20pre%C3%A7o.md) · [Sumário](Sum%C3%A1rio.md) · [O painel que parece rápido](32%20-%20O%20painel%20que%20parece%20r%C3%A1pido.md)
