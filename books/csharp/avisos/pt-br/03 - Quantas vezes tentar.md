# 3. Quantas vezes tentar

Às 8h o fornecedor começa a responder 503. Às 8h01 cada instância da central resolve tentar novamente no mesmo segundo. A recuperação fica ainda mais difícil. Como conceder outra chance ao pedido sem transformar um incidente curto em uma fila crescente?

## Faça um orçamento para uma chamada

Vamos dar ao cliente com chave até quatro segundos na política de resiliência, com um segundo por tentativa. Cabem no máximo duas repetições além da original. As pausas começam com base de 50 ms e ganham variação aleatória, o *jitter*. O prazo total pode vencer antes da terceira chamada. Os valores são pequenos para podermos observar o experimento local.

O cliente simples terá um limite de quatro segundos e nenhuma política de repetição. Desligamos redirecionamentos automáticos nos dois caminhos para que uma mudança de destino seja visível.

**Em `src/Fluxo/Fluxo.csproj`, substitua**

```xml
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.Http.Resilience" Version="10.11.1" />
  </ItemGroup>
</Project>
```

**Em `src/Fluxo/Transporte.cs`, substitua**

```csharp
    public static IServiceCollection AdicionarEnvio(this IServiceCollection servicos, Uri baseUri)
    {
        servicos.AddHttpClient("simples", c => c.BaseAddress = baseUri);
        servicos.AddHttpClient("seguro", c => c.BaseAddress = baseUri);
        servicos.AddSingleton<Transporte>();
        return servicos;
```

**Por**

```csharp
    public static IServiceCollection AdicionarEnvio(this IServiceCollection servicos, Uri baseUri)
    {
        servicos.AddHttpClient("simples", c =>
        {
            c.BaseAddress = baseUri;
            c.Timeout = TimeSpan.FromSeconds(4);
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        servicos.AddHttpClient("seguro", c => c.BaseAddress = baseUri)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
            .AddStandardResilienceHandler(o =>
            {
                o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(1);
                o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(4);
                o.Retry.MaxRetryAttempts = 2;
                o.Retry.Delay = TimeSpan.FromMilliseconds(50);
                o.Retry.UseJitter = true;
                o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(10);
                o.CircuitBreaker.MinimumThroughput = 3;
                o.CircuitBreaker.FailureRatio = 1;
                o.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(5);
            });
        servicos.AddSingleton<Transporte>();
        return servicos;
```

O [manipulador padrão do .NET](https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience) combina limite de concorrência, prazo total, repetição, disjuntor e prazo por tentativa. A política também pode repetir POSTs. É por isso que ela só entra no cliente que envia uma chave reconhecida pelo fornecedor. Mesmo nesse caminho, valide o contrato antes de usar um corpo que só pode ser lido uma vez.

## Quando parar de chamar

O disjuntor observa tentativas. Em dez segundos, com pelo menos três observações e taxa de falha de 100%, abre por cinco segundos. Uma chamada pode consumir as três tentativas. A próxima encontra o circuito aberto e falha antes de alcançar o servidor. Depois do intervalo, uma sondagem pode permitir o retorno ao estado fechado.

Queremos testar decisões sem derrubar a internet. O manipulador abaixo devolve a sequência escolhida. Zero é uma convenção do teste para aguardar até o cancelamento. Nunca enviamos o status HTTP zero.

**Arquivo `tests/Checks/ResilienciaTests.cs`**

```csharp
using System.Net;
using Fluxo;
using Microsoft.Extensions.DependencyInjection;
using Polly.CircuitBreaker;
using Xunit;

public class ResilienciaTests
{
    private sealed class Roteiro(params int[] estados) : HttpMessageHandler
    {
        public List<string?> Chaves { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken ct)
        {
            var codigo = estados[Math.Min(Chaves.Count, estados.Length - 1)];
            Chaves.Add(pedido.Headers.TryGetValues("Idempotency-Key", out var itens) ? itens.Single() : null);
            if (codigo == 0) await Task.Delay(Timeout.Infinite, ct);
            return new HttpResponseMessage((HttpStatusCode)codigo);
        }
    }

    private static ServiceProvider Montar(Roteiro roteiro)
    {
        var servicos = new ServiceCollection().AdicionarEnvio(new Uri("http://local/"));
        foreach (var nome in new[] { "simples", "seguro" })
            servicos.AddHttpClient(nome).ConfigurePrimaryHttpMessageHandler(() => roteiro);
        return servicos.BuildServiceProvider();
    }

    [Theory]
    [InlineData(503)]
    [InlineData(429)]
    [InlineData(0)]
    public async Task RepeteComMesmaChave(int primeira)
    {
        using var roteiro = new Roteiro(primeira, 200);
        using var provedor = Montar(roteiro);
        var aviso = new Aviso(Guid.NewGuid(), "Fila 3", true);
        await provedor.GetRequiredService<Transporte>().Enviar(aviso, TestContext.Current.CancellationToken);
        Assert.Equal(2, roteiro.Chaves.Count);
        Assert.All(roteiro.Chaves, chave => Assert.Equal(aviso.Id.ToString(), chave));
    }

    [Theory]
    [InlineData(503, false)]
    [InlineData(400, true)]
    [InlineData(202, false)]
    [InlineData(202, true)]
    public async Task NaoRepete(int codigo, bool segura)
    {
        using var roteiro = new Roteiro(codigo, 200);
        using var provedor = Montar(roteiro);
        var envio = provedor.GetRequiredService<Transporte>();
        await Assert.ThrowsAsync<HttpRequestException>(() =>
            envio.Enviar(new Aviso(Guid.NewGuid(), "Oi", segura), TestContext.Current.CancellationToken));
        Assert.Single(roteiro.Chaves);
    }

    [Fact]
    public async Task AbreCircuitoAposTresFalhas()
    {
        using var roteiro = new Roteiro(503);
        using var provedor = Montar(roteiro);
        var envio = provedor.GetRequiredService<Transporte>();
        var aviso = new Aviso(Guid.NewGuid(), "Fila 3", true);
        var ct = TestContext.Current.CancellationToken;
        await Assert.ThrowsAsync<HttpRequestException>(() => envio.Enviar(aviso, ct));
        await Assert.ThrowsAnyAsync<BrokenCircuitException>(() => envio.Enviar(aviso, ct));
        Assert.Equal(3, roteiro.Chaves.Count);
    }
}
```

```bash
# Máquina
./m only ResilienciaTests
./m test
```

Espere oito casos novos e 16 ao todo. Em `503, 200` e `429, 200` procure a mesma chave nas duas tentativas. Um 400 termina na primeira. Nos dois casos com 202, a sequência tem um 200 à espera. Confira que ele nunca é pedido. O cliente não repete o POST, mas também não dá a entrega por concluída. Uma espera sem resposta consome o primeiro prazo e libera a segunda tentativa. Evitamos exigir uma duração exata em milissegundos, que varia com a máquina.

**Desafio.** Eleve `MinimumThroughput` para 4. Qual expectativa de `AbreCircuitoAposTresFalhas` quebra? Execute a classe antes de voltar a 3.

**Resposta comentada.** A primeira chamada recebe três respostas HTTP 503. A política considera cada uma delas uma falha. É diferente do caso em que o servidor não responde dentro do prazo. A amostra ainda é curta. A seguinte alcança o manipulador mais uma vez. O circuito abre, mas a contagem já chegou a quatro. O recurso só protege quem compartilha essa política em execução. Reiniciar a CLI cria outra política. Observe também o [custo de repetir em várias camadas](https://aws.amazon.com/builders-library/timeouts-retries-and-backoff-with-jitter/) antes de pôr outra repetição no consumidor.

**A seguir** · [4. Quando a caixa enche](04%20-%20Quando%20a%20caixa%20enche.md)
