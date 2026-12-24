# 10. Uma API viva pode estar indisponível

O banco ficou inacessível. O processo continua aceitando HTTP e devolve respostas na porta de diagnóstico. O balanceador deveria encaminhar clientes para ele? E reiniciar todos os processos resolveria o incidente?

## Faça perguntas diferentes

A rota `/vivo` aponta que o processo consegue servir a sonda. A rota `/pronto` testa uma leitura curta na tabela necessária à busca. Ela também verifica se o host já recebeu pedido de encerramento. Um retorno saudável não garante que todos os produtos estejam corretos. Precisaremos de uma verificação de conteúdo separada.

**Arquivo `src/Api/Prontidao.cs`**

```csharp
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

public sealed class Prontidao(NpgsqlDataSource fonte, IHostApplicationLifetime vida) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext contexto,
        CancellationToken ct = default)
    {
        if (vida.ApplicationStopping.IsCancellationRequested) return HealthCheckResult.Unhealthy();
        await using var cmd = fonte.CreateCommand("SELECT centavos FROM produto WHERE loja=1 AND codigo=1");
        return await cmd.ExecuteScalarAsync(ct) is int
            ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
    }
}
```

O host passa a exigir `Dados`. A amostra em memória continua nos testes. Um erro de configuração durante uma implantação não deve transformar dados de exemplo em mercadoria oferecida ao público.

Registre as [verificações de saúde](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0) com prazo de dois segundos. Configure um [limitador de concorrência](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0) só na busca. O padrão abre oito vagas em cada processo. Quando elas acabam, o próximo cliente recebe 429 sem entrar em outra fila. As sondas ficam fora do limite da rota. A de prontidão ainda disputa conexão com a aplicação.

**Em `src/Api/Program.cs`, substitua**

```csharp
using Microsoft.Extensions.Caching.Hybrid;
using OpenTelemetry.Metrics;
```

**Por**

```csharp
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Caching.Hybrid;
using OpenTelemetry.Metrics;
```

**Em `src/Api/Program.cs`, substitua**

```csharp
            lote, s.GetRequiredService<Sinais>()));
    var modo = builder.Configuration["Cache"] ?? "off";
    if (modo == "redis") builder.Services.UsarRedis();
    builder.Services.AddHybridCache();
```

**Por**

```csharp
            lote, s.GetRequiredService<Sinais>()));
    var modo = builder.Configuration["Cache"] ?? "off";
    if (modo is not ("local" or "redis" or "off"))
        throw new InvalidOperationException("Modo de cache desconhecido.");
    if (modo == "redis") builder.Services.UsarRedis();
    builder.Services.AddHybridCache();
```

**Em `src/Api/Program.cs`, substitua**

```csharp
    });
}
else builder.Services.AddSingleton<IBusca, Amostra>();
var app = builder.Build();

app.MapGet("/busca/{loja:int}", async (int loja, IBusca busca, Sinais sinais, CancellationToken ct) =>
```

**Por**

```csharp
    });
}
else throw new InvalidOperationException("Defina Dados.");
builder.Services.AddHealthChecks().AddCheck<Prontidao>("catalogo",
    timeout: TimeSpan.FromSeconds(2));
int vagas = builder.Configuration.GetValue("Vagas", 8);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddConcurrencyLimiter("buscas", limite =>
    {
        limite.PermitLimit = vagas;
        limite.QueueLimit = 0;
    });
});
builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(8));
var app = builder.Build();
app.UseRouting();
app.UseRateLimiter();
app.MapHealthChecks("/vivo", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/pronto");

app.MapGet("/busca/{loja:int}", async (int loja, IBusca busca, Sinais sinais, CancellationToken ct) =>
```

**Em `src/Api/Program.cs`, substitua**

```csharp
    var itens = await sinais.Medir(busca, loja, ct);
    return Results.Ok(itens);
});

app.Run();
```

**Por**

```csharp
    var itens = await sinais.Medir(busca, loja, ct);
    return Results.Ok(itens);
}).RequireRateLimiting("buscas");

app.Run();
```

`UseRouting` seleciona o endpoint antes de `UseRateLimiter` consultar sua política. Com `QueueLimit` zero, o chamador percebe a saturação depressa. O custo aparece na taxa de recusas. Lembre-se do capítulo 2. Uma busca legítima recusada consome orçamento mesmo que sua resposta chegue em poucos milissegundos.

## Ocupe a única vaga

O primeiro teste compara a base de provas com uma base inexistente. O segundo configura uma vaga e usa dois sinais. Um confirma que a primeira busca entrou. O outro permite que ela saia. Entre eles, outra requisição deve receber 429. O bloco `finally` solta a primeira mesmo quando a expectativa falha.

**Arquivo `tests/Checks/OperacaoTests.cs`**

```csharp
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class OperacaoTests
{
    [Theory]
    [InlineData("provas", 200)]
    [InlineData("inexistente", 503)]
    public async Task BancoAfetaProntidao(string banco, int esperado)
    {
        using var host = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b.UseSetting("Dados", banco));
        using var http = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        using var vivo = await http.GetAsync("/vivo", ct);
        using var pronto = await http.GetAsync("/pronto", ct);
        Assert.Equal(HttpStatusCode.OK, vivo.StatusCode);
        Assert.Equal(esperado, (int)pronto.StatusCode);
    }

    private sealed class Bloqueio : IBusca
    {
        public TaskCompletionSource Entrou { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Sair { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<Item[]> Ler(int loja, CancellationToken ct)
        {
            Entrou.TrySetResult();
            await Sair.Task.WaitAsync(ct);
            return [];
        }
    }

    [Fact]
    public async Task RecusaExcesso()
    {
        var trava = new Bloqueio();
        using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Dados", "provas").UseSetting("Vagas", "1");
            b.ConfigureServices(s => s.AddSingleton<IBusca>(trava));
        });
        using var http = host.CreateClient();
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        prazo.CancelAfter(TimeSpan.FromSeconds(6));
        var primeira = http.GetAsync("/busca/1", prazo.Token);
        try
        {
            await trava.Entrou.Task.WaitAsync(prazo.Token);
            using var excesso = await http.GetAsync("/busca/2", prazo.Token);
            Assert.Equal(HttpStatusCode.TooManyRequests, excesso.StatusCode);
        }
        finally { trava.Sair.TrySetResult(); }
        using var aceita = await primeira;
        Assert.Equal(HttpStatusCode.OK, aceita.StatusCode);
        using var seguinte = await http.GetAsync("/busca/2", prazo.Token);
        Assert.Equal(HttpStatusCode.OK, seguinte.StatusCode);
    }
}
```

```bash
# Máquina
./m only OperacaoTests
./m test
```

Espere 37 casos. Em `RecusaExcesso`, a primeira busca ocupa a única vaga. A segunda recebe 429. Depois de liberar a primeira, o teste exige 200 em uma terceira chamada. Sem essa última tentativa, como saberíamos se a vaga voltou a ficar disponível? Verifique as sondas ao vivo com `./m watch` em A e `./m shell` em B.

```bash
# dev
for rota in vivo pronto; do
    curl -sS -o /dev/null -w '%{http_code}\n' "http://localhost:5590/$rota"
done
exit
```

Espere dois retornos 200. Para reproduzir a falha, encerre A e inicie um processo com nome de banco inexistente. Repita as sondas e encerre A. A alteração de ambiente acaba com o processo.

```bash
# Máquina A
docker compose exec dev env Dados=inexistente dotnet run --project src/Api --no-launch-profile -- --urls http://0.0.0.0:5590
```

O primeiro código deve continuar 200 e o segundo passar a 503. A sonda consulta um produto conhecido. Se a loja for autorizada a removê-lo, a premissa terá de mudar.

**Desafio.** Com oito conexões disponíveis, por que oito vagas de busca ainda podem ser demais?

**Resposta comentada.** Uma sonda, uma tarefa de fundo ou outra rota também pode precisar de conexão. Além disso, a dependência de estoque tem capacidade própria. Reserve margem, meça a aquisição e as recusas e só então ajuste o limite. Um limite por processo também se multiplica com as réplicas.

**A seguir** · [11. A prova em uma rede isolada](11%20-%20A%20prova%20em%20uma%20rede%20isolada.md)
