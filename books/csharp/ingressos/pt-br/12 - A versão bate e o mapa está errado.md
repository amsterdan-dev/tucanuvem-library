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
        if (DepoisDeLer is { } observar) await observar();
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
        var atual = await Bloquear(c, id, ct, refazer);
        var fila = await banco.Listar(id, ct, atual.Versao, c);
        if (DepoisDeLer is { } observar) await observar();
        if (refazer) Escrita.Repor(fila);
        else if (fila.Any(f => f.Cancelada is not null))
        {
            var historia = atual.Versao == 0
                ? fila
                : await banco.Listar(id, ct, 0, c, fila[^1].Versao);
            Escrita.Repor(historia);
        }
        var mapa = Consulta.Continuar(atual, fila);
        if (refazer || fila.Count > 0) await Salvar(c, id, mapa, ct);
        await tx.CommitAsync(ct);
        return mapa;
```

**Em `src/Api/Projetor.cs`, substitua**

```csharp
    private static async Task<Mapa> Bloquear(NpgsqlConnection c, Guid id, CancellationToken ct)
```

**Por**

```csharp
    private static async Task<Mapa> Bloquear(NpgsqlConnection c, Guid id, CancellationToken ct, bool refazer)
```

**Em `src/Api/Projetor.cs`, substitua**

```csharp
        if (!await r.ReadAsync(ct)) throw new InvalidDataException("Mapa ausente");
        return new(r.GetInt32(0), r.GetFieldValue<int[]>(1));
```

**Por**

```csharp
        if (!await r.ReadAsync(ct)) throw new InvalidDataException("Mapa ausente");
        if (refazer) return Consulta.Montar([]);
        return new(r.GetInt32(0), r.GetFieldValue<int[]>(1));
```

Uma coluna `integer[] NOT NULL` ainda pode guardar um array que contém um valor nulo. O leitor espera números inteiros em todas as posições. Tentar converter o mapa antigo para `int[]` antes de descartá-lo impediria o reparo. Após `ReadAsync`, a linha já está bloqueada. Ao refazer, devolvemos o mapa inicial sem interpretar os lugares da cópia danificada.

Na reconstrução, obtemos a mesma trava que protege um avanço normal. Começamos de quatro lugares livres e posição zero. Carregamos todo o fluxo e verificamos a identidade das reservas com `Escrita.Repor`. Essa conferência pega erros que um conjunto de lugares sozinho não consegue perceber.

E no avanço normal? O mapa sabe que o lugar 1 está ocupado, mas não guarda o número da compra. Sem esse número, um cancelamento que citasse outra compra pareceria válido. Por isso, quando o trecho novo contém um cancelamento, também conferimos a posse desde o início até a última versão desse trecho. Uma venda posterior fica para a próxima passagem. Se o mapa começou no zero, já temos toda a história necessária.

O custo aparece nas sessões longas com cancelamentos frequentes. Ainda atualizamos o mapa com o trecho novo, mas podemos precisar reler todo o passado para verificar a posse. Se isso pesar, meça a alternativa de guardar também a operação dona de cada lugar na projeção. Isso mudaria o que precisa ser salvo, recuperado e testado.

Observe o uso de `refazer` na decisão de salvar. Se não houver fatos e existir uma linha incorreta, temos que persistir o mapa inicial mesmo assim. Commit acontece no fim. Uma exceção antes dele faz o descarte da transação reverter a escrita inicial.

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

## Quatro provas de recuperação

**Arquivo `tests/Checks/ReparoTests.cs`**

```csharp
using Microsoft.AspNetCore.Hosting;
using System.Net;
using System.Net.Http.Json;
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
        cmd.CommandText = "UPDATE mapas SET livres=ARRAY[1,NULL,4] WHERE sessao=$1";
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync(ct));
        await painel.Avancar(id, ct, refazer: true);
        var corrigido = await painel.Ler(id, ct);
        Assert.Equal(1, corrigido.Versao);
        Assert.Equal([1, 2, 4], corrigido.Livres);
        Assert.Equal(f, Assert.Single(await banco.Listar(id, ct)));
    }

    [Fact]
    public async Task ReservaSemOperacao()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        Assert.True(await banco.Adicionar(id, new(1, Guid.NewGuid(), 3, null), ct));
        await painel.Avancar(id, ct);

        Assert.True(await banco.Adicionar(id, new(2, Guid.Empty, 1, null), ct));
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(id, ct));
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(id, ct, refazer: true));
        var salvo = await painel.Ler(id, ct);
        Assert.Equal(1, salvo.Versao);
        Assert.Equal([1, 2, 4], salvo.Livres);
    }

    [Fact]
    public async Task DesfazPrimeiraLinha()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        await banco.Adicionar(id, new(1, Guid.NewGuid(), 1, null), ct);
        var indevida = new Fato(2, Guid.NewGuid(), 1, Guid.NewGuid());
        await banco.Adicionar(id, indevida, ct);
        await Assert.ThrowsAsync<InvalidDataException>(() => new Bilheteria(banco).Ver(id, ct));
        var segundaVia = new Pedido(indevida.Operacao, 1, 1, indevida.Cancelada);
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            new Bilheteria(banco).Executar(id, segundaVia, ct));
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(id, ct, refazer: true));
        await using var cmd = fonte.CreateCommand("SELECT count(*) FROM mapas WHERE sessao=$1");
        cmd.Parameters.AddWithValue(id);
        Assert.Equal(0L, await cmd.ExecuteScalarAsync(ct));
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(id, ct));
        Assert.Equal(0L, await cmd.ExecuteScalarAsync(ct));

        var outra = Guid.NewGuid();
        await banco.Adicionar(outra, new(1, Guid.NewGuid(), 1, null), ct);
        await painel.Avancar(outra, ct);
        await banco.Adicionar(outra, new(2, Guid.NewGuid(), 1, Guid.NewGuid()), ct);
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(outra, ct));
        var anterior = await painel.Ler(outra, ct);
        Assert.Equal(1, anterior.Versao);
        Assert.Equal([2, 3, 4], anterior.Livres);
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
        var ct = TestContext.Current.CancellationToken;
        var url = $"/sessoes/{id}";
        using var venda = await http.PostAsJsonAsync(url + "/comandos",
            new Pedido(Guid.NewGuid(), 1, 0), ct);
        venda.EnsureSuccessStatusCode();
        using var espera = await http.GetAsync(url + "?minima=1", ct);
        Assert.Equal(HttpStatusCode.Conflict, espera.StatusCode);
        await using var fonte = Banco.Abrir("provas");
        var painel = new Projetor(fonte, new Banco(fonte));
        await painel.Avancar(id, ct);
        var mapa = await http.GetFromJsonAsync<Mapa>(url + "?minima=1", ct);
        Assert.NotNull(mapa);
        Assert.Equal(1, mapa.Versao);
        Assert.Equal([2, 3, 4], mapa.Livres);
    }
}
```

```bash
# Máquina
./m only ReparoTests
./m test
```

Com 47 aprovações, confira o que cada prova estabelece.

1. Corrompemos só uma linha derivada. O avanço incremental preserva o erro. A reconstrução corrige os lugares e o fato original continua sozinho e idêntico.
2. Inserimos na sequência uma reserva com o identificador de operação vazio. A leitura de `Linha` recusa esse dado antes que o avanço incremental publique o lugar como ocupado. Refazer o mapa também falha. A versão 1 com a cadeira 3 ocupada continua disponível.
3. Gravamos no banco de provas uma liberação do lugar certo para a reserva errada. Um mapa baseado em disponibilidade aceitaria a transição. A leitura direta por `Bilheteria.Ver`, a segunda via, o avanço e a reconstrução recusam o cancelamento. Até a primeira linha criada para bloquear a sessão desaparece com a reversão.
4. Ao hospedar a aplicação no perfil de produção, os dois caminhos administrativos devolvem 404. Uma venda funciona, mas o pedido do mapa com `minima=1` volta com 409. O teste então atua como um projetor externo, avança o mapa pelo código da aplicação e volta a consultá-lo. Agora só os lugares 2, 3 e 4 estão livres.

**Quem mantém o mapa atualizado?** O perfil de produção deste projeto fecha os botões de manutenção e não inicia um processo de projeção. Sem alguém executando `Avancar`, a leitura pode permanecer atrasada indefinidamente. Antes de atender vendas reais, a equipe precisa operar esse processo, acompanhar a diferença de versões por sessão e definir como retomar depois de falhas. Manter as rotas administrativas fechadas é só uma parte dessa decisão.

**Experimente.** Troque apenas `if (refazer) Escrita.Repor(fila);` por `if (refazer) { }`, conservando o `else if` do avanço comum. `DesfazPrimeiraLinha` denuncia o falso sucesso. Reponha a verificação.

Faça mais duas experiências, sempre uma por vez em cópia de estudo. Retire de `Bilheteria.Ver` apenas a chamada a `Escrita.Repor`. A leitura direta aceita a liberação de outra compra e `DesfazPrimeiraLinha` falha. Restaure a linha. Agora retire de `Linha.Ler` apenas a recusa de `Guid.Empty` em `Operacao`. Com uma fila só de reservas, o avanço não consulta o modelo de escrita e `ReservaSemOperacao` denuncia o erro. Restaure a condição e confirme o filtro de reparo.

Tente separar os tipos de avaria. Quando falta um número no array de lugares livres, os fatos continuam íntegros e podemos substituir a cópia. Quando a liberação aponta para outra compra, são os próprios fatos que contam uma história impossível. Nesse caso até a segunda via deve parar. Os defeitos foram inseridos diretamente em `provas`, fora do fluxo normal de vendas.

## O limite da recuperação

Enquanto um projetor trabalha, novas vendas ainda podem entrar. Uma reconstrução entrega o estado correspondente ao corte que leu. Continue avançando até a posição exigida pelo consumidor. Em fluxos longos, manter essa trava durante todo o replay pode atrasar a tela. Antes de adotar uma tabela paralela com troca de versão, meça essa espera.

Se a própria fonte desaparecer, refazer a projeção não basta. A prova final começa guardando a única coisa que a equipe não consegue deduzir do mapa.

**A seguir** · [13. A estreia em três servidores](13%20-%20A%20estreia%20em%20tr%C3%AAs%20servidores.md)
