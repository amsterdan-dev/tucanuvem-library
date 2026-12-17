# 12. A versão bate e o mapa está errado

A reserva do 3 foi confirmada na versão 1. A projeção também está na versão 1, mas mostra só o 3 como livre. O botão de atualização roda sem erro e nada muda. Por quê?

O marcador diz que o projetor já consumiu tudo. Ler o sufixo devolve uma lista vazia. Mesmo a consulta com `minima=1` aceitaria esse resultado. Precisamos de uma forma de conferir o conteúdo por um caminho independente do mapa salvo.

## Recomeçar sob o mesmo bloqueio

**Em `src/Api/Projetor.cs`, substitua**

```csharp
    }

    public async Task<Mapa> Avancar(Guid id, CancellationToken ct)
    {
        await using var c = await fonte.OpenConnectionAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var atual = await Bloquear(c, id, ct);
        var fila = await banco.Listar(id, ct, atual.Versao, c);
        var mapa = Consulta.Continuar(atual, fila);
        if (fila.Count > 0) await Salvar(c, id, mapa, ct);
        await tx.CommitAsync(ct);
        return mapa;
```

**Por**

```csharp
    }

    public async Task<Mapa> Avancar(Guid id, CancellationToken ct, bool refazer = false)
    {
        await using var c = await fonte.OpenConnectionAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var atual = await Bloquear(c, id, ct);
        if (refazer) atual = Consulta.Montar([]);
        var fila = await banco.Listar(id, ct, atual.Versao, c);
        if (refazer) Escrita.Repor(fila);
        var mapa = Consulta.Continuar(atual, fila);
        if (refazer || fila.Count > 0) await Salvar(c, id, mapa, ct);
        await tx.CommitAsync(ct);
        return mapa;
```

Na reconstrução, obtemos a mesma trava que protege um avanço normal. Começamos de quatro lugares livres e posição zero. Carregamos todo o fluxo e verificamos a identidade das reservas com `Escrita.Repor`. Essa conferência pega erros que um conjunto de lugares sozinho não consegue perceber.

Observe o segundo uso de `refazer` na decisão de salvar. Se não houver fatos e existir uma linha incorreta, temos que persistir o mapa inicial mesmo assim. Commit acontece no fim. Uma exceção antes dele faz o descarte da transação reverter a escrita inicial.

**Em `src/Api/Program.cs`, substitua**

```csharp
    return Results.Ok(mapa);
});
app.MapPost("/sessoes/{id:guid}/projetar",
    (Guid id, Projetor painel, CancellationToken ct) => painel.Avancar(id, ct));
app.MapPost("/sessoes/{id:guid}/comandos",
    async (Guid id, Pedido pedido, Bilheteria loja, CancellationToken ct) =>
```

**Por**

```csharp
    return Results.Ok(mapa);
});
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Laboratorio"))
{
    app.MapPost("/sessoes/{id:guid}/projetar",
        (Guid id, Projetor painel, CancellationToken ct) => painel.Avancar(id, ct));
    app.MapPost("/sessoes/{id:guid}/reconstruir",
        (Guid id, Projetor painel, CancellationToken ct) => painel.Avancar(id, ct, refazer: true));
}
app.MapPost("/sessoes/{id:guid}/comandos",
    async (Guid id, Pedido pedido, Bilheteria loja, CancellationToken ct) =>
```

Em `Development` e `Laboratorio` podemos apertar os dois botões. No perfil `Production` as duas rotas ficam fora da aplicação. Em um serviço publicado seria preciso prover uma rotina de projeção, autenticar e autorizar operações administrativas, registrar quem as iniciou e limitar sua concorrência. Mudar o nome do ambiente não é controle de acesso.

## Três provas de recuperação

**Arquivo `tests/Checks/ReparoTests.cs`**

```csharp
using Microsoft.AspNetCore.Hosting;
using System.Net;
using Xunit;

public class ReparoTests
{
    private readonly Guid id = Guid.NewGuid();

    [Fact]
    public async Task CorrigeMesmoNaMesmaVersao()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        var f = new Fato(1, Guid.NewGuid(), 3, null);
        await banco.Adicionar(id, f, ct);
        await painel.Avancar(id, ct);
        await using var cmd = fonte.CreateCommand("UPDATE mapas SET livres=ARRAY[3] WHERE sessao=$1");
        cmd.Parameters.AddWithValue(id);
        await cmd.ExecuteNonQueryAsync(ct);
        var ruim = await painel.Avancar(id, ct);
        Assert.Equal([3], ruim.Livres);
        await painel.Avancar(id, ct, refazer: true);
        var bom = await painel.Ler(id, ct);
        Assert.Equal([1, 2, 4], bom.Livres);
        Assert.Equal(f, Assert.Single(await banco.Listar(id, ct)));
    }

    [Fact]
    public async Task DesfazPrimeiraLinha()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        await banco.Adicionar(id, new(1, Guid.NewGuid(), 1, null), ct);
        await banco.Adicionar(id, new(2, Guid.NewGuid(), 1, Guid.NewGuid()), ct);
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(id, ct, refazer: true));
        await using var cmd = fonte.CreateCommand("SELECT count(*) FROM mapas WHERE sessao=$1");
        cmd.Parameters.AddWithValue(id);
        Assert.Equal(0L, await cmd.ExecuteScalarAsync(ct));
    }

    [Theory]
    [InlineData("projetar")]
    [InlineData("reconstruir")]
    public async Task SemManutencao(string rota)
    {
        await using var app = new Ensaio();
        await using var prod = app.WithWebHostBuilder(b => b.UseEnvironment("Production"));
        using var http = prod.CreateClient();
        var r = await http.PostAsync($"/sessoes/{id}/{rota}", null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
    }
}
```

```bash
# Máquina
./m only ReparoTests
./m test
```

Com 46 aprovações, confira o que cada prova estabelece.

1. Corrompemos só uma linha derivada. O avanço incremental preserva o erro. A reconstrução corrige os lugares e o fato original continua sozinho e idêntico.
2. Gravamos no banco de provas uma liberação do lugar certo para a reserva errada. Um mapa baseado em disponibilidade aceitaria a transição. A verificação de posse lança uma exceção. Até a primeira linha criada para bloquear a sessão desaparece com a reversão.
3. Ao hospedar a aplicação no perfil de produção, os dois caminhos administrativos devolvem 404.

**Experimente.** Retire temporariamente a linha inteira `if (refazer) Escrita.Repor(fila)` na reconstrução. `DesfazPrimeiraLinha` denuncia o falso sucesso. Reponha a verificação.

## O limite da recuperação

Enquanto um projetor trabalha, novas vendas ainda podem entrar. Uma reconstrução entrega o estado correspondente ao corte que leu. Continue avançando até a posição exigida pelo consumidor. Em fluxos longos, manter essa trava durante todo o replay pode atrasar a tela. Antes de adotar uma tabela paralela com troca de versão, meça essa espera.

Se a própria fonte desaparecer, refazer a projeção não basta. A prova final começa guardando a única coisa que a equipe não consegue deduzir do mapa.

**A seguir** · [13. A estreia em três servidores](13%20-%20A%20estreia%20em%20tr%C3%AAs%20servidores.md)
