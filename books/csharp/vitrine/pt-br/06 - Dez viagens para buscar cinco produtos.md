# 6. Dez viagens para buscar cinco produtos

Um colega propõe iniciar dez tarefas em paralelo. Antes de decidir, Bia quer saber onde o tempo foi gasto e quanto trabalho a mudança deixaria para o fornecedor. Conseguimos pedir todas as posições de uma vez?

## Separe três intervalos

O intervalo `banco.abrir` envolve a obtenção da conexão. Pode incluir a abertura física, sobretudo na primeira chamada. `banco.ler` cobre comando, leitura e materialização. `estoque.consultar` envolve uma viagem ao serviço simulado.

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

    private async Task<NpgsqlConnection> AbrirMedindo(CancellationToken ct)
    {
        using var espera = sinais?.Fonte.StartActivity("banco.abrir");
        return await fonte.OpenConnectionAsync(ct);
    }

    public async Task<Item[]> Ler(int loja, CancellationToken ct)
    {
        await using var conexao = await AbrirMedindo(ct);
        using var consulta = sinais?.Fonte.StartActivity("banco.ler");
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
            using var span = sinais?.Fonte.StartActivity("estoque.consultar");
            span?.SetTag("posicoes", grupo.Length);
            disponiveis.UnionWith(await estoque.Disponiveis(grupo, ct));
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

Além de contar chamadas, o teste verifica o número de posições distintas, a ordem dos intervalos do banco e os preços. Repita a distribuição do capítulo anterior. Se a versão em lote esquecer o depósito 1, perderemos os produtos 1 e 5. Se ela contar cada posição como um produto, o 3 aparecerá duas vezes. As dez consultas separadas e a consulta em lote devem devolver os mesmos quatro códigos, na mesma ordem.

**Arquivo `tests/Checks/LoteTests.cs`**

```csharp
using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class LoteTests
{
    private sealed class Espiao : IEstoque
    {
        public HashSet<Posicao> Recebidas { get; } = [];
        public Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct)
        {
            Recebidas.UnionWith(pedido);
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
        var itens = await sinais.Medir(oferta, 2, TestContext.Current.CancellationToken);
        Assert.Equal(new[] { 1, 2, 3, 5 }, itens.Select(i => i.Codigo));
        Assert.Equal(new[] { 2001, 2002, 2003, 2005 }, itens.Select(i => i.Centavos));
        Assert.Equal(10, estoque.Recebidas.Count);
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

Espere 23 testes. Para investigar manualmente, inicie A com a configuração abaixo, consulte `/busca/2` em B como no capítulo 3 e conte os registros `Activity.DisplayName` de estoque. Encerre A antes de trocar a configuração. Repita com `Lote=true`.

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
