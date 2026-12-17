# 11. Quatro cadeiras livres e duas vendas

Lia chega depois da sessão e encontra as quatro cadeiras livres. “Então ninguém reservou?” Uma foto do mapa não permite responder. Faça o experimento com duas histórias.

| Posição | Primeira história | Segunda história | Ocupação na segunda |
| --- | --- | --- | --- |
| 0 | Sala vazia | Sala vazia | 0 |
| 1 | | Reservar 2 | 1 |
| 2 | | Reservar 3 | 2 |
| 3 | | Liberar 2 | 1 |
| 4 | | Liberar 3 | 0 |

No fim, ambas oferecem os mesmos lugares. Na segunda, duas reservas foram desfeitas. A maior ocupação simultânea foi 2. Nada aqui diz quantas pessoas compareceram. Para responder a essa pergunta precisaríamos registrar a entrada.

## Defina onde parar

O endereço `/sessoes/{id}/versoes/2` deve devolver a sala exatamente depois do segundo fato. `?minima=2` aceitaria uma tela na posição 4. Na segunda história essas duas respostas têm **lugares diferentes**.

**Em `src/Api/Banco.cs`, substitua**

```csharp

    public async Task<List<Fato>> Listar(Guid id, CancellationToken ct,
        int depois = 0, NpgsqlConnection? conexao = null)
    {
        const string sql = """
            SELECT versao, operacao, tipo, formato, dados::text
            FROM eventos WHERE sessao = $1 AND versao > $2 ORDER BY versao
            """;
        await using var cmd = conexao is null ? fonte.CreateCommand(sql) : new NpgsqlCommand(sql, conexao);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(depois);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var fatos = new List<Fato>();
```

**Por**

```csharp

    public async Task<List<Fato>> Listar(Guid id, CancellationToken ct,
        int depois = 0, NpgsqlConnection? conexao = null, int ate = int.MaxValue)
    {
        const string sql = """
            SELECT versao, operacao, tipo, formato, dados::text
            FROM eventos WHERE sessao = $1
            AND versao > $2 AND versao <= $3 ORDER BY versao
            """;
        await using var cmd = conexao is null ? fonte.CreateCommand(sql) : new NpgsqlCommand(sql, conexao);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(depois);
        cmd.Parameters.AddWithValue(ate);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var fatos = new List<Fato>();
```

O limite inferior do sufixo continua exclusivo. O limite superior do corte é inclusivo. Além de reduzir o volume transferido, essa escolha impede que um evento posterior entre acidentalmente no cálculo.

**Arquivo `src/Api/Balanco.cs`**

```csharp
public record Balanco(Mapa Mapa, int Reservas, int Cancelamentos, int Pico)
{
    public static Balanco Calcular(IReadOnlyList<Fato> fatos)
    {
        Escrita.Repor(fatos);
        int reservas = 0, cancelamentos = 0, pico = 0;
        foreach (var f in fatos)
        {
            if (f.Cancelada is null) reservas++;
            else cancelamentos++;
            pico = Math.Max(pico, reservas - cancelamentos);
        }
        return new(Consulta.Montar(fatos), reservas, cancelamentos, pico);
    }
}
```

`Escrita.Repor` confere a integridade da sequência, inclusive a identidade da reserva cancelada. Depois somamos os fatos por tipo, acompanhando o maior saldo visto até cada posição. Por fim montamos o mapa. Percorremos uma lista pequena mais de uma vez em memória para manter cada responsabilidade visível. Há uma única leitura do histórico no banco por consulta.

**Em `src/Api/Program.cs`, substitua**

```csharp
    return recibo is null ? Results.Conflict() : Results.Ok(recibo);
});
app.Run();

```

**Por**

```csharp
    return recibo is null ? Results.Conflict() : Results.Ok(recibo);
});
app.MapGet("/sessoes/{id:guid}/versoes/{ate:int}",
    async (Guid id, int ate, Banco banco, CancellationToken ct) =>
{
    if (ate < 0) return Results.BadRequest();
    var fatos = await banco.Listar(id, ct, ate: ate);
    var corte = Balanco.Calcular(fatos);
    return corte.Mapa.Versao == ate ? Results.Ok(corte) : Results.NotFound();
});
app.Run();

```

Versão negativa é um pedido inválido. Zero representa a origem até para uma sessão sem eventos, seguindo a convenção do primeiro capítulo. Pedir uma posição que ainda não existe devolve 404. Uma sequência inconsistente exige investigação. Evite transformar corrupção de dados em uma resposta tranquila de “não encontrei”.

## Consulte sem mover o projetor

**Arquivo `tests/Checks/TempoTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using Xunit;

public class TempoTests
{
    private readonly Guid id = Guid.NewGuid();

    [Fact]
    public async Task MesmoMapaOutraSessaoDeVendas()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        var url = $"/sessoes/{id}";
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        Pedido[] pedidos = [new(a, 2, 0), new(b, 3, 1),
            new(Guid.NewGuid(), 2, 2, a), new(Guid.NewGuid(), 3, 3, b)];
        foreach (var p in pedidos)
            (await http.PostAsJsonAsync(url + "/comandos", p, ct)).EnsureSuccessStatusCode();

        var meio = await http.GetFromJsonAsync<Balanco>(url + "/versoes/2", ct);
        Assert.Equal([1, 4], meio!.Mapa.Livres);
        Assert.Equal(0, meio.Cancelamentos);
        var fim = await http.GetFromJsonAsync<Balanco>(url + "/versoes/4", ct);
        Assert.Equal([1, 2, 3, 4], fim!.Mapa.Livres);
        Assert.Equal((2, 2, 2), (fim.Reservas, fim.Cancelamentos, fim.Pico));
        Assert.Equal(0, (await http.GetFromJsonAsync<Mapa>(url, ct))!.Versao);
    }

    [Theory]
    [InlineData(-1, HttpStatusCode.BadRequest)]
    [InlineData(0, HttpStatusCode.OK)]
    [InlineData(1, HttpStatusCode.NotFound)]
    public async Task Limites(int numero, HttpStatusCode esperado)
    {
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        var r = await http.GetAsync($"/sessoes/{id}/versoes/{numero}", TestContext.Current.CancellationToken);
        Assert.Equal(esperado, r.StatusCode);
    }
}
```

```bash
# Máquina
./m only TempoTests
./m test
```

São 42 casos. `MesmoMapaOutraSessaoDeVendas` verifica o corte intermediário e o balanço final. O GET comum continua na versão 0. A consulta histórica não adiantou a projeção.

**Experimente.** Substitua `Math.Max(pico, reservas - cancelamentos)` apenas por `reservas - cancelamentos`. O saldo final segue correto e o pico cai de 2 para 0. Volte ao cálculo do máximo.

Se Lia pedir esse relatório milhares de vezes por minuto, avalie outra projeção com contadores incrementais. Para investigações ocasionais, o custo de reler uma sessão pode ser mais atraente que manter outra tabela sempre atualizada. Meça o comprimento dos fluxos e a frequência das leituras antes de escolher.

**A seguir** · [12. A versão bate e o mapa está errado](12%20-%20A%20vers%C3%A3o%20bate%20e%20o%20mapa%20est%C3%A1%20errado.md)
