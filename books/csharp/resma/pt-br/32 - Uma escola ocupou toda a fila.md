# 32. Uma escola ocupou toda a fila

Davi e Clara clicam juntos. Bia chega um instante depois. Se houver duas vagas globais, a Aurora pode tomar as duas. Desenhe primeiro um bilhete por empresa e depois um par de cadeiras compartilhadas.

**Arquivo `src/Resma.Web/Operacao/Cota.cs`**

```csharp
using System.Collections.Concurrent;

public class Cota
{
    readonly ConcurrentDictionary<string, SemaphoreSlim> empresas = new();
    readonly SemaphoreSlim global = new(2, 2);

    public async Task<IResult> Usar(string empresa, Func<CancellationToken,Task<IResult>> tarefa,
        CancellationToken ct)
    {
        var local = empresas.GetOrAdd(empresa, _ => new(1, 1));
        if (!await local.WaitAsync(0, ct)) return Results.StatusCode(429);
        try
        {
            if (!await global.WaitAsync(100, ct)) return Results.StatusCode(429);
            try { return await Espera.Tentar(tarefa, ct); }
            finally { global.Release(); }
        }
        finally { local.Release(); }
    }
}
```

Só usamos nomes vindos das contas cadastradas. Uma chave arbitrária na URL faria o dicionário crescer a cada grafia. O `finally` externo protege inclusive a falha da segunda espera. Cada liberação corresponde a uma aquisição. Limitamos concorrência. Um cliente que faz muitas chamadas curtas em sequência exigiria também uma taxa por janela.

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
builder.Services.AddSingleton<Relogio>();
```

**Por**

```csharp
builder.Services.AddSingleton<Relogio>();
builder.Services.AddSingleton<Cota>();
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            Relogio tempo, Responder redator, CancellationToken ct) =>
```

**Por**

```csharp
            Relogio tempo, Responder redator, Cota cota, CancellationToken ct) =>
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            return await Espera.Tentar(Resposta, ct);
```

**Por**

```csharp
            return await cota.Usar(s.Empresa, Resposta, ct);
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            Sessao s, Separador leitor, CancellationToken ct) =>
```

**Por**

```csharp
            Sessao s, Separador leitor, Cota cota, CancellationToken ct) =>
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            var estado = await Espera.Tentar(async t =>
```

**Por**

```csharp
            var estado = await cota.Usar(s.Empresa, async t =>
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            int? gramas, string? unidade, string? modo, CancellationToken ct) =>
```

**Por**

```csharp
            int? gramas, string? unidade, string? modo, Cota cota, CancellationToken ct) =>
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            return Results.Ok(await Indice.Buscar(db, s.Empresa, lista, q, modo, ct));
```

**Por**

```csharp
            if (modo is not ("vetor" or "ambas") ||
                lista.Length == 0 || BuscaTextual.PareceCodigo(q))
                return Results.Ok(BuscaTextual.Buscar(lista, q));
            return await cota.Usar(s.Empresa, async t =>
                Results.Ok(await Indice.Buscar(db, s.Empresa, lista, q, modo, t)), ct);
```

## Prova sem depender da velocidade da máquina

**Arquivo `tests/Resma.Tests/Fila.cs`**

```csharp
using Microsoft.AspNetCore.Http;

public class Fila
{
    [Fact]
    public async Task DevolveVaga()
    {
        var c = new Cota();
        var ct = TestContext.Current.CancellationToken;
        var porta = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var primeira = c.Usar("Aurora", async t => {
            await porta.Task.WaitAsync(t);
            return Results.Ok();
        }, ct);
        static Task<IResult> Livre(CancellationToken _) => Task.FromResult(Results.Ok());
        static int? Codigo(IResult r) => ((IStatusCodeHttpResult)r).StatusCode;
        Assert.Equal(429, Codigo(await c.Usar("Aurora", Livre, ct)));
        var segunda = c.Usar("Maré", async t => {
            await porta.Task.WaitAsync(t);
            return Results.Ok();
        }, ct);
        try { Assert.Equal(429, Codigo(await c.Usar("Terceira", Livre, ct))); }
        finally { porta.TrySetResult(); }
        Assert.Equal(200, Codigo(await primeira));
        Assert.Equal(200, Codigo(await segunda));
        Assert.Equal(200, Codigo(await c.Usar("Terceira", Livre, ct)));
        Assert.Equal(200, Codigo(await c.Usar("Aurora", Livre, ct)));
    }
}
```

Use `./m testar`. Retire a liberação local, mantendo o bloco `finally` vazio. A tentativa da terceira empresa depois da liberação ainda recebe 429. Um teste que terminasse depois de atender Bia deixaria passar um bloqueio permanente. Restaure a linha e repita. Enquanto uma sugestão demora na bancada, salve outra ficha manualmente. A gravação não depende da cota.

A terceira empresa é fictícia e existe só na prova do semáforo. Sem a vaga global ela seria atendida enquanto as duas primeiras ainda esperam. Remova temporariamente a restrição aumentando as duas ocorrências de 2 em `new(2, 2)` para 3. O segundo 429 deve virar 200. Reponha a capacidade e observe a recuperação das vagas.

**Suba duas réplicas no papel.** Quantas vagas existem agora? Cada processo teria duas, e as empresas também poderiam ocupar uma por processo. Decida se isso cabe na capacidade do modelo antes de escalar. O servidor de inferência do exercício ainda processa uma chamada por vez. A vaga na aplicação limita a pressão e não garante processamento paralelo.

[Sumário](Sum%C3%A1rio.md) · [Onde foram parar os segundos?](33%20-%20Onde%20foram%20parar%20os%20segundos.md)
