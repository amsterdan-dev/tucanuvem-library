# 25. A fila que cabe no bolso

O receptor consegue ler mil mensagens por segundo e o trabalhador processa duzentas. Guardar o excesso em memória funciona durante um teste curto. Por quanto tempo?

Se as taxas permanecerem constantes, acumulamos oitocentas mensagens por segundo. Uma fila de oito mil lugares absorve aproximadamente dez segundos de excesso quando começa vazia. Um limite torna a pressão visível ao produtor. A escolha entre esperar, recusar e descartar depende de quem ainda tem uma cópia confiável.

O canal de .NET comporta dois inteiros e usa a política de espera. Duas chamadas de `TryWrite` conseguem espaço. A terceira informa que não entrou. O ensaio consome o primeiro item antes de chamar `WriteAsync`, liberando a vaga. Depois sinaliza fim e lê até a conclusão. Esperar pelo terceiro item antes de liberar espaço na mesma tarefa bloquearia a experiência.

### Arquivo `aulas/25Limite.cs`

```csharp
using System.Threading.Channels;

public sealed class Limite() : Etapa(25, "3,6", "2,3")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var canal=Channel.CreateBounded<int>(2);
        Mesa.Exigir(canal.Writer.TryWrite(1) && canal.Writer.TryWrite(2),"vaga");
        var aceito=canal.Writer.TryWrite(3);
        Mesa.Exigir(!aceito,"capacidade");
        var fila=new List<int>{await canal.Reader.ReadAsync()};
        if (!risco) await canal.Writer.WriteAsync(3);
        canal.Writer.Complete();
        await foreach(var valor in canal.Reader.ReadAllAsync()) fila.Add(valor);
        return $"{fila.Count},{fila.Sum()}";
    }
}
```

## Antes de conferir

Na execução correta lemos três números com soma 6. Ignorar o retorno falso deixa apenas 1 e 2. O limite não garante durabilidade em caso de queda. Uma API que responde sucesso após enfileirar somente em memória fez uma promessa que precisa ser examinada.

```bash
docker compose run --rm -T dev bash montar aula 25
docker compose run --rm -T dev bash montar erro 25
docker compose run --rm -T dev bash montar aula 25
```

```text
25 OK | 3,6 | alvo 3,6
25 DIVERGIU | 2,3 | alvo 3,6
25 OK | 3,6 | alvo 3,6
```

Com o atalho, rode `./m aula 25`, depois `./m erro 25` (saída 42) e novamente `./m aula 25`.

## Agora é com você

Um painel atualiza uma seta a cada segundo, enquanto o histórico serve para investigar falhas. Ambos podem descartar posições intermediárias?

## Uma forma de conferir

A visualização pode preferir mostrar só a última posição verificável. O histórico precisa receber o conjunto acordado com o produtor. Separe esses caminhos. Para a entrada durável, considere recusar com indicação de nova tentativa quando não for possível persistir. Preserve a identidade na repetição.

[Capacidade e políticas dos canais de .NET](https://learn.microsoft.com/pt-br/dotnet/core/extensions/channels)

---

[O número dois chegou primeiro](24%20-%20O%20n%C3%BAmero%20dois%20chegou%20primeiro.md) · [Sumário](Sum%C3%A1rio.md) · [A obrigação nasce junto da leitura](26%20-%20A%20obriga%C3%A7%C3%A3o%20nasce%20junto%20da%20leitura.md)
