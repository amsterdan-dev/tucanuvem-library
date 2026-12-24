# 9. Um Redis e duas memórias

Bia atualiza um preço e limpa o cache. O cliente vê o valor novo. Ao recarregar a página, volta ao anterior. As duas instâncias da API usam o mesmo Redis. Como isso ainda é possível?

## Desenhe os lugares onde o preço pode estar

```text
instância A → memória A ─┐
                          ├→ Redis → em caso de falta, consultar a origem
instância B → memória B ─┘
```

Cada processo consulta sua memória primeiro. Só procura a cópia compartilhada se precisar. Quando falta nos dois níveis, o próprio processo consulta a origem. O Redis não abre uma conexão com o PostgreSQL.

Inclua o [provedor de cache distribuído](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/distributed?view=aspnetcore-10.0) e um serviço Redis sem porta publicada. O conteúdo é descartável. Desligamos o salvamento em disco e usamos memória temporária no contêiner. Uma reinicialização pode devolver a carga à origem de uma vez.

**Em `src/Api/Api.csproj`, substitua**

```xml
    <PackageReference Include="Npgsql" Version="10.0.4" />
    <PackageReference Include="Microsoft.Extensions.Caching.Hybrid" Version="10.11.1" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <PackageReference Include="Npgsql" Version="10.0.4" />
    <PackageReference Include="Microsoft.Extensions.Caching.Hybrid" Version="10.11.1" />
    <PackageReference Include="Microsoft.Extensions.Caching.StackExchangeRedis" Version="10.0.16" />
  </ItemGroup>
</Project>
```

**Em `compose.yaml`, substitua**

```yaml
      ASPNETCORE_ENVIRONMENT: Development
      BANCO_CHAVE: ${BANCO_CHAVE:-}
      Dados: vitrine
    depends_on:
      db:
        condition: service_healthy
```

**Por**

```yaml
      ASPNETCORE_ENVIRONMENT: Development
      BANCO_CHAVE: ${BANCO_CHAVE:-}
      REDIS_CHAVE: ${REDIS_CHAVE:-}
      Dados: vitrine
    depends_on:
      redis:
        condition: service_healthy
      db:
        condition: service_healthy
```

**Em `compose.yaml`, substitua**

```yaml
      - ./carga:/scripts:ro
    command: ["run", "--quiet", "/scripts/busca.js"]
volumes:
  dados:
```

**Por**

```yaml
      - ./carga:/scripts:ro
    command: ["run", "--quiet", "/scripts/busca.js"]
  redis:
    image: redis:8.6.10-alpine
    environment:
      REDISCLI_AUTH: ${REDIS_CHAVE:-}
    command: ["sh", "-ec", 'exec redis-server --save "" --appendonly no --requirepass "$$REDISCLI_AUTH"']
    healthcheck:
      test: ["CMD-SHELL", "redis-cli ping | grep -qx PONG"]
      interval: 2s
      timeout: 4s
      retries: 30
    tmpfs:
      - /data
volumes:
  dados:
```

Crie uma chave exclusiva para o Redis. A variável `REDISCLI_AUTH` permite que o cliente da própria imagem autentique a sondagem. Em `command`, o dólar duplicado adia a expansão para o shell do serviço. A credencial ainda é acessível a quem administra o Docker. Use este arranjo somente na bancada local.

```bash
# Máquina
if ! grep -q '^REDIS_CHAVE=.' .env; then
    chave=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
    printf 'REDIS_CHAVE=%s\n' "$chave" >> .env
fi
docker compose up -d --build --wait
docker compose exec redis redis-cli ping
```

Espere `PONG`. Acrescente o preparo ao script. Mantenha o mesmo `.env` nas próximas partidas.

**Em `m`, substitua**

```bash
            printf 'BANCO_CHAVE=%s\n' "$chave" >> .env
        fi
        docker compose up -d --build --wait ;;
    down) fixed "$@"; docker compose down ;;
```

**Por**

```bash
            printf 'BANCO_CHAVE=%s\n' "$chave" >> .env
        fi
        if ! grep -q '^REDIS_CHAVE=.' .env; then
            chave=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
            printf 'REDIS_CHAVE=%s\n' "$chave" >> .env
        fi
        docker compose up -d --build --wait ;;
    down) fixed "$@"; docker compose down ;;
```

## Mostre uma leitura que veio de outra instância

`UsarRedis` registra o segundo nível. A configuração `Cache=redis` liga a combinação. Mantemos `off` para comparar versões sem aquecimento oculto e `local` para investigar apenas a memória do processo.

**Arquivo `src/Api/Compartilhar.cs`**

```csharp
using StackExchange.Redis;

public static class Compartilhar
{
    public static void UsarRedis(this IServiceCollection servicos)
    {
        servicos.AddStackExchangeRedisCache(o =>
        {
            o.ConfigurationOptions = new ConfigurationOptions
            {
                EndPoints = { "redis:6379" },
                Password = Environment.GetEnvironmentVariable("REDIS_CHAVE"),
                ConnectTimeout = 3000, ConnectRetry = 1, AsyncTimeout = 3000
            };
            o.InstanceName = "vitrine:";
        });
    }
}
```

**Em `src/Api/Program.cs`, substitua**

```csharp
            lote, s.GetRequiredService<Sinais>()));
    var modo = builder.Configuration["Cache"] ?? "off";
    builder.Services.AddHybridCache();
    builder.Services.AddSingleton<IBusca>(s => modo switch
    {
        "off" => s.GetRequiredService<Oferta>(),
        "local" => new Guardada(s.GetRequiredService<Oferta>(),
            s.GetRequiredService<HybridCache>(), banco, TimeSpan.FromSeconds(5)),
        _ => throw new InvalidOperationException("Modo de cache desconhecido.")
```

**Por**

```csharp
            lote, s.GetRequiredService<Sinais>()));
    var modo = builder.Configuration["Cache"] ?? "off";
    if (modo == "redis") builder.Services.UsarRedis();
    builder.Services.AddHybridCache();
    builder.Services.AddSingleton<IBusca>(s => modo switch
    {
        "off" => s.GetRequiredService<Oferta>(),
        "local" or "redis" => new Guardada(s.GetRequiredService<Oferta>(),
            s.GetRequiredService<HybridCache>(), banco, TimeSpan.FromSeconds(5)),
        _ => throw new InvalidOperationException("Modo de cache desconhecido.")
```

No teste, crie dois provedores de serviço independentes, A e B. Cada um tem seu próprio `HybridCache`. Compartilham uma origem de teste e o Redis real. Use uma chave exclusiva para que uma execução antiga não faça o teste passar.

**Arquivo `tests/Checks/RedisTests.cs`**

```csharp
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class RedisTests
{
    private static ServiceProvider Criar()
    {
        var s = new ServiceCollection();
        s.AddLogging();
        s.UsarRedis();
        s.AddHybridCache();
        return s.BuildServiceProvider();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task DuasMemorias(int loja)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var um = Criar();
        await using var dois = Criar();
        var prefixo = "teste-" + Guid.NewGuid();
        var dados = new Origem();
        Guardada Instancia(ServiceProvider s) =>
            new(dados, s.GetRequiredService<HybridCache>(), prefixo, TimeSpan.FromMinutes(1));
        var a = Instancia(um);
        var b = Instancia(dois);
        async Task EsperarRedis()
        {
            using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
            prazo.CancelAfter(TimeSpan.FromSeconds(5));
            var redis = um.GetRequiredService<IDistributedCache>();
            while (await redis.GetAsync($"{prefixo}:busca:v1:{loja}", prazo.Token) is null)
                await Task.Delay(25, prazo.Token);
        }
        try
        {
            var antigo = (await a.Ler(loja, ct)).Single();
            await EsperarRedis();
            dados.Preco = 9000;
            Assert.Equal(antigo, (await b.Ler(loja, ct)).Single());
            Assert.Equal(1, dados.Leituras);
            await a.Invalidar(loja, ct);
            var novo = (await a.Ler(loja, ct)).Single();
            await EsperarRedis();
            Assert.NotEqual(antigo, novo);
            Assert.Equal(antigo, (await b.Ler(loja, ct)).Single());
            Assert.Equal(2, dados.Leituras);
            await using var tres = Criar();
            var c = Instancia(tres);
            Assert.Equal(novo, (await c.Ler(loja, ct)).Single());
            Assert.Equal(2, dados.Leituras);
            await b.Invalidar(loja, ct);
            Assert.Equal(novo, (await b.Ler(loja, ct)).Single());
            Assert.Equal(3, dados.Leituras);
            await EsperarRedis();
        }
        finally { await a.Invalidar(loja, CancellationToken.None); }
    }
}
```

```bash
# Máquina
./m up
./m only RedisTests
./m test
```

Espere 34 testes. A primeira leitura em A alimenta o cache. Antes de alterar a origem, `EsperarRedis` confirma que a entrada ficou visível no segundo nível. Encontramos essa necessidade durante a construção do exemplo. Sem essa verificação, B às vezes consultava a origem já alterada e a experiência mudava de significado. Esperar por uma condição com prazo torna a prova reproduzível.

A invalida e lê o preço novo. Chegamos à segunda consulta à origem. B conserva o preço anterior na própria memória. Antes de invalidar B, ligue C, uma terceira instância sem memória local. Ela encontra o valor novo e o contador permanece em dois. A cópia compartilhada atendeu C.

Agora B invalida. Esse comando também remove a chave do Redis. Na leitura seguinte, B mostra o mesmo preço que C e o contador chega a três. Preços iguais não revelam de onde vieram os dados. Qual das duas leituras exigiu trabalho da origem? O contador responde. As memórias desta experiência duram um minuto. O teste faz as leituras antes do vencimento e aguarda a publicação no Redis.

**Desafio.** Reduzir o prazo local para um segundo garante que um preço antigo desapareça de todas as telas em um segundo?

**Resposta comentada.** Não. É preciso considerar a duração no segundo nível, o instante da mudança e leituras em trânsito. Para exigir atualização estrita, consulte a fonte autoritativa no momento de confirmar a compra. Para a vitrine, negocie um atraso aceitável e acompanhe a proporção de respostas que ainda contêm valores antigos.

**A seguir** · [10. Uma API viva pode estar indisponível](10%20-%20Uma%20API%20viva%20pode%20estar%20indispon%C3%ADvel.md)
