# 31. O atendimento não pode esperar para sempre

Uma leitura de quatro segundos e outra de quarenta podem dar a mesma resposta. Para Clara são produtos diferentes. Em um papel divida os quatro minutos do turno entre ler, corrigir, consultar e responder. Quanto você deixaria para a tentativa opcional?

## Um orçamento de espera

Escolhemos vinte segundos para o experimento. Em uma máquina ocupada, uma inferência real pode superar esse limite até com uma pergunta curta. Faça a chamada do capítulo 5 separadamente para distinguir falta de recursos de erro de configuração. Se quiser mudar o teto, anote primeiro o custo para quem espera. Ligue o cancelamento do navegador ao nosso relógio. Se o navegador já foi embora, deixe a interrupção subir. Se o nosso limite venceu enquanto o usuário continua ali, explique que ele pode seguir sem sugestão. O cliente e a aplicação precisam cooperar. Abandonar apenas a espera de uma tarefa não garante que ela tenha parado.

**Arquivo `src/Resma.Web/Operacao/Espera.cs`**

```csharp
using System.Text.Json;
public static class Espera
{
    public static async Task<IResult> Tentar(Func<CancellationToken,Task<IResult>> trabalho,
        CancellationToken pedido, int ms = 20000)
    {
        using var tempo = CancellationTokenSource.CreateLinkedTokenSource(pedido);
        tempo.CancelAfter(ms);
        try { return await trabalho(tempo.Token); }
        catch (OperationCanceledException) when (!pedido.IsCancellationRequested)
        { return Falha("tempo"); }
        catch (HttpRequestException) { return Falha("indisponivel"); }
        catch (JsonException) { return Falha("formato"); }
    }
    static IResult Falha(string motivo) =>
        Results.Json(new { motivo, acao = "Continue à mão." }, statusCode: 503);
}
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            return Results.Ok(await redator.Entrega(s.Empresa, f.Ler().Bairro, tempo.Hoje, ct));
```

**Por**

```csharp
            return await Espera.Tentar(async t =>
                Results.Ok(await redator.Entrega(s.Empresa, f.Ler().Bairro, tempo.Hoje, t)), ct);
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            var resultado = await leitor.Ler(string.Join("\n", f.Ler().Mensagens), ct);
```

**Por**

```csharp
            object? resultado = null;
            var estado = await Espera.Tentar(async t =>
            {
                resultado = await leitor.Ler(string.Join("\n", f.Ler().Mensagens), t);
                return Results.Ok();
            }, ct);
            if (resultado == null) return estado;
```

**Arquivo `tests/Resma.Tests/Demora.cs`**

```csharp
using Microsoft.AspNetCore.Http;

public class Demora
{
    [Fact]
    public async Task Limite()
    {
        using var eco = new Eco("{}", 30000);
        var r = await Espera.Tentar(async t =>
        {
            await new Separador(eco).Ler("teste", t);
            return Results.Ok();
        }, TestContext.Current.CancellationToken, 100);
        Assert.Equal(503, ((IStatusCodeHttpResult)r).StatusCode);
        Assert.Single(eco.Entradas);
    }
}
```

Execute `./m testar`. Com a mesa aberta e o banco ativo, pare o modelo em B com `docker compose stop modelo`. Clique em **Analisar pedido**. Na mesa procure o aviso para continuar manualmente. Como desenvolvedor, observe 503 na aba Rede e confirme que ainda consegue salvar uma ficha nova. Reative com `./m modelo texto` e repita explicitamente. Uma resposta bem formada com unidade inválida continua sendo uma proposta rejeitada pelas regras, mesmo quando o transporte funcionou.

**Vale tentar mais uma vez automaticamente?** Se a primeira chamada já gastou o tempo total, a segunda nasce fora do orçamento. Se o formato é incompatível, repetir talvez só aumente a fila. Escolhemos uma tentativa por ação humana. Se adotar repetição para uma falha transitória, desconte o tempo já gasto e conte a nova chamada na cota.

[Sumário](Sum%C3%A1rio.md) · [Uma escola ocupou toda a fila](32%20-%20Uma%20escola%20ocupou%20toda%20a%20fila.md)
