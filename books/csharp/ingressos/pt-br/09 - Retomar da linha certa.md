# 9. Retomar da linha certa

Lia deixa um bilhete no projetor. “Já conferi até a linha 38.” Há quarenta fatos na sessão. Quais você precisa ler? E se a linha 40 estiver lá, mas a 39 sumiu?

O bilhete vale junto com o mapa que ele descreve. Se alguém atualizar os lugares e esquecer a posição, o projetor pode tentar aplicar de novo a reserva de uma cadeira que já aparece ocupada. A atualização para porque essa passagem é inválida. A venda continua registrada uma única vez. Se adiantar a posição sem os lugares, uma venda some do mapa. Vamos gravar os dois valores no mesmo `UPDATE`.

## Um marcador por sessão

**Em `src/Api/Consulta.cs`, substitua**

```csharp
{
    public static Mapa Montar(IEnumerable<Fato> fatos)
    {
        var livres = new SortedSet<int>(Enumerable.Range(1, 4));
        int versao = 0;
        foreach (var f in fatos)
        {
```

**Por**

```csharp
{
    public static Mapa Montar(IEnumerable<Fato> fatos)
        => Continuar(new(0, [1, 2, 3, 4]), fatos);

    public static Mapa Continuar(Mapa baseAtual, IEnumerable<Fato> fatos)
    {
        var livres = new SortedSet<int>(baseAtual.Livres);
        int versao = baseAtual.Versao;
        foreach (var f in fatos)
        {
```

`Continuar` copia os lugares iniciais. Exige que o próximo fato venha imediatamente após a posição conhecida. A versão 38 pede `versao > 38` em ordem crescente. A posição 38 já está refletida nos lugares.

**Em `src/Api/Banco.cs`, substitua**

```csharp
    }

    public async Task<List<Fato>> Listar(Guid id, CancellationToken ct)
    {
        await using var cmd = fonte.CreateCommand("""
            SELECT versao, operacao, tipo, formato, dados::text
            FROM eventos WHERE sessao = $1 ORDER BY versao
            """);
        cmd.Parameters.AddWithValue(id);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var fatos = new List<Fato>();
```

**Por**

```csharp
    }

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

Uma chamada comum continua pedindo desde o início. Para projetar, vamos reutilizar a conexão que já abriu a transação. Se cada projetor ocupasse uma conexão e aguardasse outra para ler eventos, um pool pequeno poderia ficar inteiro em espera.

Não generalize o marcador para várias sessões juntando tudo em uma sequência global. [PostgreSQL pode deixar lacunas em sequências](https://www.postgresql.org/docs/18/functions-sequence.html). E uma transação pode obter 39 e confirmar depois da que obteve 40. Avançar até o maior número visível pode pular justamente o 39. Aqui a posição vem do predecessor da própria sessão.

## Quem segura o bilhete

**Em `src/Api/Projetor.cs`, substitua**

```csharp
    public async Task<Mapa> Avancar(Guid id, CancellationToken ct)
    {
        var mapa = Consulta.Montar(await banco.Listar(id, ct));
        await using var cmd = fonte.CreateCommand("""
            INSERT INTO mapas(sessao, versao, livres) VALUES ($1, $2, $3)
            ON CONFLICT (sessao) DO UPDATE SET versao = $2, livres = $3
            WHERE mapas.versao <= $2
            """);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(mapa.Versao);
        cmd.Parameters.AddWithValue(mapa.Livres);
        await cmd.ExecuteNonQueryAsync(ct);
        return await Ler(id, ct);
    }
}
```

**Por**

```csharp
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
    }

    public Func<Task>? DepoisDeLer { get; init; }

    private static async Task<Mapa> Bloquear(NpgsqlConnection c, Guid id, CancellationToken ct)
    {
        await using var inicio = new NpgsqlCommand("""
            INSERT INTO mapas VALUES ($1, 0, ARRAY[1,2,3,4]) ON CONFLICT DO NOTHING
            """, c);
        inicio.Parameters.AddWithValue(id);
        await inicio.ExecuteNonQueryAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT versao, livres FROM mapas WHERE sessao = $1 FOR UPDATE
            """, c);
        cmd.Parameters.AddWithValue(id);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) throw new InvalidDataException("Mapa ausente");
        return new(r.GetInt32(0), r.GetFieldValue<int[]>(1));
    }

    private static async Task Salvar(NpgsqlConnection c, Guid id, Mapa mapa, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand("""
            UPDATE mapas SET versao = $2, livres = $3 WHERE sessao = $1
            """, c);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(mapa.Versao);
        cmd.Parameters.AddWithValue(mapa.Livres);
        if (await cmd.ExecuteNonQueryAsync(ct) != 1) throw new InvalidDataException("Mapa ausente");
    }
}
```

A inserção inicial resolve o caso em que ainda não há linha para bloquear. [FOR UPDATE](https://www.postgresql.org/docs/18/explicit-locking.html) faz o concorrente que também quer atualizar essa linha esperar. Depois de obter a posição, lemos o sufixo, aplicamos e confirmamos a transação. O leitor de eventos é descartado antes de usar a conexão para salvar.

Esse bloqueio protege a projeção. Um escritor pode acrescentar um evento depois da leitura do sufixo. O mapa continua correto para a versão anunciada. O próximo avanço recolhe o que ficou de fora.

## A gravação que poderia voltar no tempo

Seis pessoas lendo a mesma versão podem concordar mesmo quando a trava está faltando. Mude a ordem dos acontecimentos. O mapa está em 1. O primeiro projetor lê a venda 2 e para. O guichê confirma a venda 3. Se outro projetor puder gravar o mapa 3 e o primeiro gravar o 2 depois, a cadeira 4 voltará a parecer livre.

A propriedade opcional `DepoisDeLer` é uma pausa controlada pelo teste. Sem ela, a aplicação segue em frente. Enquanto o primeiro está parado, pergunte ao banco por outra conexão se você pode travar a mesma linha **agora**. O [`NOWAIT` do PostgreSQL](https://www.postgresql.org/docs/18/sql-select.html#SQL-FOR-UPDATE-SHARE) faz a pergunta sem esperar. Esperamos a recusa específica de trava indisponível. Um tempo esgotado por lentidão do computador não serviria como prova.

Depois iniciamos o segundo projetor e liberamos o primeiro. Um entrega o mapa 2, o outro o 3. A leitura final precisa encontrar apenas a cadeira 2 livre. A verificação direta da trava evita depender da ordem em que o computador escolheu executar as duas tarefas.

**Arquivo `tests/Checks/MarcadorTests.cs`**

```csharp
using Xunit;

public class MarcadorTests
{
    private readonly Guid id = Guid.NewGuid();

    [Fact]
    public async Task SoDepois()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        await banco.Adicionar(id, new(1, Guid.NewGuid(), 1, null), ct);
        await banco.Adicionar(id, new(2, Guid.NewGuid(), 4, null), ct);
        var novos = await banco.Listar(id, ct, 1);
        Assert.Equal(2, Assert.Single(novos).Versao);
    }

    [Fact]
    public async Task Salto()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        await banco.Adicionar(id, new(1, Guid.NewGuid(), 1, null), ct);
        await painel.Avancar(id, ct);
        await banco.Adicionar(id, new(3, Guid.NewGuid(), 3, null), ct);
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(id, ct));
        var antes = await painel.Ler(id, ct);
        Assert.Equal(1, antes.Versao);
        Assert.Equal([2, 3, 4], antes.Livres);
        await banco.Adicionar(id, new(2, Guid.NewGuid(), 2, null), ct);
        var depois = await painel.Avancar(id, ct);
        Assert.Equal(3, depois.Versao);
        Assert.Equal([4], depois.Livres);
    }

    [Fact]
    public async Task Concorrentes()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        await banco.Adicionar(id, new(1, Guid.NewGuid(), 3, null), ct);
        var mapas = await Task.WhenAll(Enumerable.Range(1, 6).Select(_ => painel.Avancar(id, ct)));
        Assert.All(mapas, mapa =>
        {
            Assert.Equal(1, mapa.Versao);
            Assert.Equal([1, 2, 4], mapa.Livres);
        });

        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
        prazo.CancelAfter(TimeSpan.FromSeconds(30));
        var limite = prazo.Token;
        var leu = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var liberar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var lento = new Projetor(fonte, banco)
        {
            DepoisDeLer = async () =>
            {
                leu.SetResult();
                await liberar.Task.WaitAsync(limite);
            }
        };
        await banco.Adicionar(id, new(2, Guid.NewGuid(), 1, null), limite);
        var primeiro = lento.Avancar(id, limite);
        Task<Mapa> segundo;
        try
        {
            await leu.Task.WaitAsync(limite);
            await banco.Adicionar(id, new(3, Guid.NewGuid(), 4, null), limite);
            await using var consulta = fonte.CreateCommand(
                "SELECT versao FROM mapas WHERE sessao=$1 FOR UPDATE NOWAIT");
            consulta.Parameters.AddWithValue(id);
            var erro = await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
                consulta.ExecuteScalarAsync(limite));
            Assert.Equal(Npgsql.PostgresErrorCodes.LockNotAvailable, erro.SqlState);
            segundo = painel.Avancar(id, limite);
        }
        finally { liberar.TrySetResult(); }

        Assert.Equal(2, (await primeiro).Versao);
        Assert.Equal(3, (await segundo).Versao);
        var salvo = await painel.Ler(id, limite);
        Assert.Equal(3, salvo.Versao);
        Assert.Equal([2], salvo.Livres);
    }
}
```

```bash
# Máquina
./m only MarcadorTests
./m test
```

Os 35 testes incluem seis projetores sobre a mesma sessão. Todos chegam ao mesmo resultado. Já `Salto` usa acesso direto à tabela de teste para fabricar as versões 1 e 3, algo que a API normal impediria. O avanço falha e a tela continua na versão 1. A reposição sintética da linha 2 mostra como a retomada funciona. Em operação real, investigue a origem da lacuna e recupere o fato autêntico.

**Experimente.** Inclua a versão corrente mudando `> $2` para `>= $2`. `SoDepois` encontra dois eventos quando esperava um. Restaure o comparador estrito. Uma única igualdade mudaria o significado do marcador em todas as retomadas.

**A seguir** · [10. O que mostrar a quem acabou de comprar](10%20-%20O%20que%20mostrar%20a%20quem%20acabou%20de%20comprar.md)
