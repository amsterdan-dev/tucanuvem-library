# 8. Rápida e com o preço de ontem

Bia faz a mesma busca duas vezes. A segunda resposta chega depressa. Logo depois, a loja muda um preço e o valor antigo continua na tela. Qual foi a melhoria e qual foi o custo?

## Defina quem pode compartilhar uma resposta

Nosso exemplo só varia por loja e versão dos dados. Toda pessoa na mesma loja vê os mesmos preços. Uma operação com moeda, contrato, região ou permissão individual precisaria ampliar a chave ou deixar de compartilhar o resultado. Decida primeiro por quanto tempo a tela pode mostrar um valor antigo.

Use [HybridCache](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/hybrid?view=aspnetcore-10.0) para guardar o resultado de `IBusca`. O prefixo separa origens de dados. A chave inclui a loja. Altere o formato da chave quando mudar a representação armazenada.

**Em `src/Api/Api.csproj`, substitua**

```xml
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.21.0" />
    <PackageReference Include="Npgsql" Version="10.0.4" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.21.0" />
    <PackageReference Include="Npgsql" Version="10.0.4" />
    <PackageReference Include="Microsoft.Extensions.Caching.Hybrid" Version="10.11.1" />
  </ItemGroup>
</Project>
```

**Arquivo `src/Api/Guardada.cs`**

```csharp
using Microsoft.Extensions.Caching.Hybrid;

public sealed class Guardada(IBusca origem, HybridCache cache, string prefixo, TimeSpan local) : IBusca
{
    private string Chave(int loja) => $"{prefixo}:busca:v1:{loja}";

    public async Task<Item[]> Ler(int loja, CancellationToken ct) =>
        await cache.GetOrCreateAsync<Item[]>(Chave(loja),
            token => new ValueTask<Item[]>(origem.Ler(loja, token)),
            new HybridCacheEntryOptions
            {
                LocalCacheExpiration = local,
                Expiration = TimeSpan.FromMinutes(1)
            }, cancellationToken: ct);

    public ValueTask Invalidar(int loja, CancellationToken ct) =>
        cache.RemoveAsync(Chave(loja), ct);
}
```

`GetOrCreateAsync` procura o valor existente. Quando precisa fabricá-lo, fornece um token à função de busca. Chamadores concorrentes da mesma chave podem compartilhar essa execução dentro da instância. Evite capturar o token de apenas um cliente para determinar o destino do trabalho compartilhado.

Na aplicação, use cinco segundos para a cópia local. A expiração de um minuto será relevante para o segundo nível do próximo capítulo. Mantenha o cache desligado por padrão para preservar a comparação de carga.

**Em `src/Api/Program.cs`, substitua**

```csharp
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
```

**Por**

```csharp
using Microsoft.Extensions.Caching.Hybrid;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
```

**Em `src/Api/Program.cs`, substitua**

```csharp
    builder.Services.AddSingleton<IEstoque, Simulador>();
    var lote = builder.Configuration.GetValue("Lote", true);
    builder.Services.AddSingleton<IBusca>(s =>
        new Oferta(s.GetRequiredService<Catalogo>(), s.GetRequiredService<IEstoque>(),
            lote, s.GetRequiredService<Sinais>()));
}
else builder.Services.AddSingleton<IBusca, Amostra>();
```

**Por**

```csharp
    builder.Services.AddSingleton<IEstoque, Simulador>();
    var lote = builder.Configuration.GetValue("Lote", true);
    builder.Services.AddSingleton(s =>
        new Oferta(s.GetRequiredService<Catalogo>(), s.GetRequiredService<IEstoque>(),
            lote, s.GetRequiredService<Sinais>()));
    var modo = builder.Configuration["Cache"] ?? "off";
    builder.Services.AddHybridCache();
    builder.Services.AddSingleton<IBusca>(s => modo switch
    {
        "off" => s.GetRequiredService<Oferta>(),
        "local" => new Guardada(s.GetRequiredService<Oferta>(),
            s.GetRequiredService<HybridCache>(), banco, TimeSpan.FromSeconds(5)),
        _ => throw new InvalidOperationException("Modo de cache desconhecido.")
    });
}
else builder.Services.AddSingleton<IBusca, Amostra>();
```

## Observe três estados e uma disputa

O teste de cache frio exige a leitura da origem. O de cache quente exige reutilização. Para reconhecer um valor antigo, mude o preço na origem sem mudar a chave. Depois invalide e confirme o novo valor. O teste de concorrência segura a primeira fabricação enquanto dez leitores pedem a mesma entrada.

**Arquivo `tests/Checks/CacheTests.cs`**

```csharp
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class Origem : IBusca
{
    public int Leituras;
    public int Preco = 1001;
    public TaskCompletionSource? Pausa;

    public async Task<Item[]> Ler(int loja, CancellationToken ct)
    {
        Interlocked.Increment(ref Leituras);
        if (Pausa is not null) await Pausa.Task.WaitAsync(ct);
        return [new Item(1, Preco + loja - 1)];
    }
}

public class CacheTests
{
    private static ServiceProvider Criar()
    {
        var servicos = new ServiceCollection();
        servicos.AddHybridCache();
        return servicos.BuildServiceProvider();
    }

    [Fact]
    public async Task FrioQuenteEAntigo()
    {
        using var app = Criar();
        var ct = TestContext.Current.CancellationToken;
        var baseDados = new Origem();
        var busca = new Guardada(baseDados, app.GetRequiredService<HybridCache>(), "x", TimeSpan.FromMinutes(1));
        Assert.Equal(1001, (await busca.Ler(1, ct))[0].Centavos);
        baseDados.Preco = 4001;
        Assert.Equal(1001, (await busca.Ler(1, ct))[0].Centavos);
        Assert.Equal(1, baseDados.Leituras);
        await busca.Invalidar(1, ct);
        Assert.Equal(4001, (await busca.Ler(1, ct))[0].Centavos);
        Assert.Equal(2, baseDados.Leituras);
    }

    [Fact]
    public async Task LojasSeparadas()
    {
        using var app = Criar();
        var ct = TestContext.Current.CancellationToken;
        var origem = new Origem();
        var cache = app.GetRequiredService<HybridCache>();
        var busca = new Guardada(origem, cache, "x", TimeSpan.FromMinutes(1));
        Assert.Equal(1001, (await busca.Ler(1, ct))[0].Centavos);
        Assert.Equal(1002, (await busca.Ler(2, ct))[0].Centavos);

        origem.Preco = 4001;
        await busca.Invalidar(1, ct);
        Assert.Equal(4001, (await busca.Ler(1, ct))[0].Centavos);
        Assert.Equal(1002, (await busca.Ler(2, ct))[0].Centavos);
        Assert.Equal(3, origem.Leituras);

        var outra = new Guardada(origem, cache, "y", TimeSpan.FromMinutes(1));
        Assert.Equal(4002, (await outra.Ler(2, ct))[0].Centavos);
        Assert.Equal(4, origem.Leituras);
    }

    [Fact]
    public async Task UmaFabricacao()
    {
        using var app = Criar();
        var ct = TestContext.Current.CancellationToken;
        var dados = new Origem { Pausa = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        var busca = new Guardada(dados, app.GetRequiredService<HybridCache>(), "x", TimeSpan.FromMinutes(1));
        var tarefas = Enumerable.Range(1, 10).Select(_ => busca.Ler(1, ct)).ToArray();
        dados.Pausa.SetResult();
        await Task.WhenAll(tarefas);
        Assert.Equal(1, dados.Leituras);
    }

    [Fact]
    public async Task Expira()
    {
        using var app = Criar();
        var ct = TestContext.Current.CancellationToken;
        var dados = new Origem();
        var busca = new Guardada(dados, app.GetRequiredService<HybridCache>(), "x", TimeSpan.FromSeconds(1));
        await busca.Ler(1, ct);
        dados.Preco = 6001;
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
        prazo.CancelAfter(TimeSpan.FromSeconds(8));
        while ((await busca.Ler(1, prazo.Token))[0].Centavos != 6001)
            await Task.Delay(100, prazo.Token);
        Assert.Equal(2, dados.Leituras);
    }
}
```

```bash
# Máquina
./m only CacheTests
./m test
```

Espere 32 testes. O caso de expiração consulta até observar o novo preço, com prazo máximo. O relógio só participa onde o prazo é a própria regra.

Experimente a memória da aplicação. Ligue o cache e o rastreamento em A. Chame a rota duas vezes seguidas em B e novamente depois da expiração.

```bash
# Máquina A
docker compose exec dev env Cache=local Telemetria=true dotnet run --project src/Api --no-launch-profile -- --urls http://0.0.0.0:5590
```

```bash
# Máquina B
./m shell
```

```bash
# dev
for vez in 1 2; do
    curl -fsS http://localhost:5590/busca/2 | jq '.[0]'
done
sleep 6
curl -fsS http://localhost:5590/busca/2 | jq '.[0]'
exit
```

Espere três resultados iguais. Procure o intervalo de estoque na primeira e na última busca. A ausência dele na segunda, junto com o resultado correto, indica que a origem foi poupada. Pare A.

**Desafio.** Remova `:{loja}` do fim da chave, execute a classe e restaure. Um índice de acerto maior seria uma boa notícia?

**Resposta comentada.** `LojasSeparadas` recebe 1.001 quando esperava 1.002 na origem simulada. Uma chave incompleta favorece acertos indevidos. Para um preço vinculante, confirme o valor atual no fechamento da venda, mesmo que a vitrine admita alguns segundos de atraso.

## Uma loja, dois catálogos

No caso `LojasSeparadas`, o preço de origem muda para 4001. Invalidamos apenas a loja 1. Tente prever as três leituras seguintes, incluindo a consulta com o prefixo `y`. Quantas vezes a origem foi consultada desde o início?

**Resposta comentada.** Em `x`, a loja 1 lê 4001 da origem e a loja 2 ainda vê 1002 da cópia. Em `y`, falta a cópia da loja 2. Ela lê 4002 da origem. Foram quatro idas à origem, duas no começo e mais duas agora. O preço antigo aqui é intencional. Esse teste delimita o efeito de invalidar uma chave. Se a alteração comercial valer para as duas lojas, precisamos invalidar ambas ou aceitar e comunicar o atraso.

**A seguir** · [9. Um Redis e duas memórias](09%20-%20Um%20Redis%20e%20duas%20mem%C3%B3rias.md)
