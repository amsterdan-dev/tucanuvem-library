# 6. Dez viagens para buscar cinco produtos

Um colega propõe iniciar dez tarefas em paralelo. Antes de decidir, Bia quer saber onde o tempo foi gasto e quanto trabalho a mudança deixaria para o fornecedor. Conseguimos pedir todas as posições de uma vez?

## Separe três intervalos

O intervalo `banco.abrir` envolve a obtenção da conexão. Pode incluir a abertura física, sobretudo na primeira chamada. `banco.ler` cobre comando, leitura e materialização. `estoque.consultar` envolve uma viagem ao serviço simulado.

No capítulo 3 marcamos o erro da busca. Se o estoque falhar e só a busca receber `Error`, qual das três etapas aparecerá num filtro de falhas? Nenhuma. Abra um intervalo por operação e marque o erro antes de propagar a exceção. A regra de desistência continua valendo. O custo da busca inteira ainda entra uma única vez em `busca.ms`.

O parâmetro `Func<Task<T>>` recebe uma função que só inicia o trabalho quando a chamamos. Assim, o intervalo já existe quando o trabalho começa. Usamos o mesmo método para uma conexão, uma lista de itens e uma lista de posições. Apenas o estoque informa quantas posições consultou.

**Em `src/Api/Sinais.cs`, substitua**

```csharp
    public void Dispose()
```

**Por**

```csharp
    public static async Task<T> Etapa<T>(Sinais? sinais, string nome, CancellationToken ct,
        Func<Task<T>> executar, int? posicoes = null)
    {
        using var etapa = sinais?.Fonte.StartActivity(nome);
        if (posicoes.HasValue) etapa?.SetTag("posicoes", posicoes.Value);
        try
        {
            return await executar();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception erro)
        {
            etapa?.SetStatus(ActivityStatusCode.Error);
            etapa?.SetTag("error.type", erro.GetType().FullName);
            throw;
        }
    }

    public void Dispose()
```

**Em `src/Api/Catalogo.cs`, substitua**

```csharp
using Npgsql;

public sealed class Catalogo(NpgsqlDataSource fonte) : IBusca
{
    public static NpgsqlDataSource Abrir(string banco, int limite = 8) =>
```

**Por**

```csharp
using Npgsql;

public sealed class Catalogo(NpgsqlDataSource fonte, Sinais? sinais = null) : IBusca
{
    public static NpgsqlDataSource Abrir(string banco, int limite = 8) =>
```

**Em `src/Api/Catalogo.cs`, substitua**

```csharp
        }.ConnectionString);

    public async Task<Item[]> Ler(int loja, CancellationToken ct)
    {
        await using var conexao = await fonte.OpenConnectionAsync(ct);
        await using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
```

**Por**

```csharp
        }.ConnectionString);

    public async Task<Item[]> Ler(int loja, CancellationToken ct)
    {
        await using var conexao = await Sinais.Etapa(sinais, "banco.abrir", ct,
            async () => await fonte.OpenConnectionAsync(ct));
        return await Sinais.Etapa(sinais, "banco.ler", ct, () => Consultar(conexao, loja, ct));
    }

    private async Task<Item[]> Consultar(NpgsqlConnection conexao, int loja, CancellationToken ct)
    {
        await using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
```

Vamos preservar o modo antigo para comparar. `lote` decide se passamos todas as posições ou criamos uma chamada por posição. O conjunto de disponíveis permite filtrar na ordem original, mesmo se o fornecedor devolver posições fora de ordem. Um depósito com estoque basta para manter o produto.

**Em `src/Api/Estoque.cs`, substitua**

```csharp
}

public sealed class Oferta(IBusca origem, IEstoque estoque) : IBusca
{
    public async Task<Item[]> Ler(int loja, CancellationToken ct)
```

**Por**

```csharp
}

public sealed class Oferta(IBusca origem, IEstoque estoque, bool lote = false, Sinais? sinais = null) : IBusca
{
    public async Task<Item[]> Ler(int loja, CancellationToken ct)
```

**Em `src/Api/Estoque.cs`, substitua**

```csharp
        }).ToArray();
        var disponiveis = new HashSet<Posicao>();
        foreach (var p in pedido)
            disponiveis.UnionWith(await estoque.Disponiveis([p], ct));
        return itens.Where(i => disponiveis.Contains(new(i.Codigo, 1)) ||
            disponiveis.Contains(new(i.Codigo, 2))).ToArray();
```

**Por**

```csharp
        }).ToArray();
        var disponiveis = new HashSet<Posicao>();
        async Task Consultar(Posicao[] grupo)
        {
            var resposta = await Sinais.Etapa(sinais, "estoque.consultar", ct,
                () => estoque.Disponiveis(grupo, ct), grupo.Length);
            disponiveis.UnionWith(resposta);
        }
        if (lote) await Consultar(pedido);
        else foreach (var p in pedido) await Consultar([p]);
        return itens.Where(i => disponiveis.Contains(new(i.Codigo, 1)) ||
            disponiveis.Contains(new(i.Codigo, 2))).ToArray();
```

O construtor de `Oferta` mantém o padrão antigo para o exemplo do capítulo 5. Na aplicação, a configuração `Lote` passa a selecionar o modo agrupado por padrão. O mesmo binário permite reproduzir a regressão com `Lote=false`.

**Em `src/Api/Program.cs`, substitua**

```csharp
    builder.Services.AddSingleton<Catalogo>();
    builder.Services.AddSingleton<IEstoque, Simulador>();
    builder.Services.AddSingleton<IBusca>(s =>
        new Oferta(s.GetRequiredService<Catalogo>(), s.GetRequiredService<IEstoque>()));
}
else builder.Services.AddSingleton<IBusca, Amostra>();
```

**Por**

```csharp
    builder.Services.AddSingleton<Catalogo>();
    builder.Services.AddSingleton<IEstoque, Simulador>();
    var lote = builder.Configuration.GetValue("Lote", true);
    builder.Services.AddSingleton<IBusca>(s =>
        new Oferta(s.GetRequiredService<Catalogo>(), s.GetRequiredService<IEstoque>(),
            lote, s.GetRequiredService<Sinais>()));
}
else builder.Services.AddSingleton<IBusca, Amostra>();
```

## Verifique o desenho da chamada

A figura resume o caminho de uma busca na segunda loja. O intervalo exterior inclui todos os demais. Somar o pai aos filhos contaria o mesmo tempo duas vezes.

```text
catalogo.buscar
├── banco.abrir
├── banco.ler
└── estoque.consultar    10 vezes com 1 posição
                         ou 1 vez com 10 posições
```

Comece pela loja 1 nos dois modos. Os cinco produtos devem aparecer sem uma única chamada ao estoque. Se retirarmos esse atalho quando o lote está ligado, o simulador ainda devolverá a lista completa e a viagem extra poderá passar despercebida. Depois de conferir a primeira loja, limpe os intervalos e meça a segunda.

O espião conta chamadas ao estoque e guarda todas as posições recebidas, inclusive as repetidas. O teste ordena essa lista e a compara com os cinco códigos em cada um dos dois depósitos. Confira também a ordem dos intervalos do banco e os preços. Repita a distribuição do capítulo anterior. Se a versão em lote esquecer o depósito 1, perderemos os produtos 1 e 5. Se ela contar cada posição como um produto, o 3 aparecerá duas vezes. As dez consultas separadas e a consulta em lote devem devolver os mesmos quatro códigos, na mesma ordem.

`LocalizaFalha` usa o estoque que sempre lança a mesma exceção. A primeira chamada simula a interrupção pela dependência, com o pedido do cliente ainda ativo. A segunda cancela o pedido antes de lançar a exceção. Preveja os dois estados. O intervalo do estoque termina antes da busca. Ambos devem registrar `Error` e o tipo da exceção na primeira situação. Na segunda, espere `Unset` e nenhum `error.type`. Para testar sua previsão, remova só a chamada a `etapa?.SetStatus` em uma cópia. O intervalo do estoque perde a marca e a busca continua com ela. Restaure e repita.

**Arquivo `tests/Checks/LoteTests.cs`**

```csharp
using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class LoteTests
{
    private sealed class Interrupcao(CancellationTokenSource fim, bool cancelar) : IEstoque
    {
        public Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct)
        {
            if (cancelar) fim.Cancel();
            throw new OperationCanceledException(ct);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LocalizaFalha(bool cancelar)
    {
        using var sinais = new Sinais(NullLogger<Sinais>.Instance);
        var etapas = new List<Activity>();
        using var ouvinte = new ActivityListener
        {
            ShouldListenTo = fonte => fonte == sinais.Fonte,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = etapas.Add
        };
        ActivitySource.AddActivityListener(ouvinte);
        using var fim = new CancellationTokenSource();
        var oferta = new Oferta(new Amostra(), new Interrupcao(fim, cancelar), true, sinais);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sinais.Medir(oferta, 2, fim.Token));

        Assert.Equal(new[] { "estoque.consultar", "catalogo.buscar" }, etapas.Select(e => e.DisplayName));
        foreach (var etapa in etapas)
        {
            Assert.Equal(cancelar ? ActivityStatusCode.Unset : ActivityStatusCode.Error, etapa.Status);
            Assert.Equal(cancelar ? null : typeof(OperationCanceledException).FullName,
                etapa.GetTagItem("error.type"));
        }
    }

    private sealed class Espiao : IEstoque
    {
        public int Chamadas { get; private set; }
        public List<Posicao> Recebidas { get; } = [];
        public Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct)
        {
            Chamadas++;
            Recebidas.AddRange(pedido);
            return Task.FromResult(pedido.Where(p => p.Codigo switch
            {
                1 => p.Deposito == 1,
                2 => p.Deposito == 2,
                3 => true,
                4 => false,
                _ => p.Deposito == 1
            }).ToArray());
        }
    }

    [Theory]
    [InlineData(false, 10)]
    [InlineData(true, 1)]
    public async Task MesmosItens(bool lote, int viagens)
    {
        using var sinais = new Sinais(NullLogger<Sinais>.Instance);
        var etapas = new List<string>();
        using var ouvinte = new ActivityListener
        {
            ShouldListenTo = fonte => fonte == sinais.Fonte,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = a => etapas.Add(a.DisplayName)
        };
        ActivitySource.AddActivityListener(ouvinte);
        await using var banco = Catalogo.Abrir("provas");
        var estoque = new Espiao();
        var oferta = new Oferta(new Catalogo(banco, sinais), estoque, lote, sinais);
        var ct = TestContext.Current.CancellationToken;
        var primeira = await sinais.Medir(oferta, 1, ct);
        Assert.Equal(await new Amostra().Ler(1, ct), primeira);
        Assert.Equal(0, estoque.Chamadas);
        Assert.DoesNotContain("estoque.consultar", etapas);
        etapas.Clear();

        var itens = await sinais.Medir(oferta, 2, ct);
        Assert.Equal(new[] { 1, 2, 3, 5 }, itens.Select(i => i.Codigo));
        Assert.Equal(new[] { 2001, 2002, 2003, 2005 }, itens.Select(i => i.Centavos));
        Assert.Equal(viagens, estoque.Chamadas);
        var esperadas = Enumerable.Range(1, 5)
            .SelectMany(i => new[] { new Posicao(i, 1), new Posicao(i, 2) });
        Assert.Equal(esperadas, estoque.Recebidas.OrderBy(p => p.Codigo).ThenBy(p => p.Deposito));
        Assert.Equal("banco.abrir", etapas[0]);
        Assert.Equal("banco.ler", etapas[1]);
        Assert.Equal(viagens, etapas.Count(n => n == "estoque.consultar"));
        Assert.Equal("catalogo.buscar", etapas.Last());
    }
}
```

```bash
# Máquina
./m only LoteTests
./m test
```

Espere 25 testes. Em uma cópia, troque a função `() => estoque.Disponiveis(grupo, ct)` por `async () => { if (lote) await estoque.Disponiveis(grupo, ct); return await estoque.Disponiveis(grupo, ct); }`. Quantas viagens o rastreamento vai mostrar? O intervalo continua sendo um só, mas `estoque.Chamadas` chega a dois. O teste precisa falhar mesmo que os produtos sejam iguais. Desfaça a duplicação e repita o teste. Para investigar manualmente, inicie A com a configuração abaixo, consulte `/busca/2` em B como no capítulo 3 e conte os registros `Activity.DisplayName` de estoque. Encerre A antes de trocar a configuração. Repita com `Lote=true`.

```bash
# Máquina A
docker compose exec dev env Telemetria=true Lote=false dotnet run --project src/Api --no-launch-profile -- --urls http://0.0.0.0:5590
```

## Repita a carga sem a exportação detalhada

```bash
# Máquina A
./m build -warnaserror
docker compose exec dev dotnet run --project src/Api --no-build --no-launch-profile -- --urls http://0.0.0.0:5590
```

Aqueça as duas rotas em B exatamente como no capítulo 5. Execute o gerador e depois encerre A.

```bash
# Máquina B
./m carga
```

| Medida no laboratório de desenvolvimento | Individual | Em lote |
| --- | ---: | ---: |
| Respostas corretas | 50 | 50 |
| Buscas boas | 45 | 50 |
| Média geral | 124,16 ms | 15,80 ms |
| p95 | 1.207,55 ms | 124 ms |
| Média da loja 2 | 1.207,80 ms | 123,80 ms |

**Desafio.** Se o fornecedor aceitar no máximo quatro posições por requisição, ainda escolheria uma única chamada?

**Resposta comentada.** Dividiria dez posições em grupos de quatro, quatro e duas. Três esperas sequenciais de 120 ms excedem a meta. Antes de paralelizar, negociaria o limite de concorrência e a resposta a falhas parciais. O simulador cobra o mesmo tempo por lote de qualquer tamanho. Meça essa hipótese no serviço real.

**A seguir** · [7. Uma vaga no pool](07%20-%20Uma%20vaga%20no%20pool.md)
