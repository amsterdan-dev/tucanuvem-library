# 3. Duas saídas para a última peça

Lia preenche uma retirada de uma unidade. Mauro faz o mesmo no balcão vizinho. Temos uma regra para impedir saldo negativo e agora queremos um comprovante de cada saída. Se cada operação gravar saldo e comprovante na mesma transação, a última peça estará protegida?

Antes de responder, faça a conta do fechamento. Para uma peça sem reposição durante o experimento, precisamos que **saldo inicial = saldo final + soma das retiradas**. Um saldo final igual a zero sozinho não responde quanto foi entregue.

## Preserve o cadastro ao acrescentar o histórico

Pare A e confira a linha que atravessará a mudança. Se retomou de uma pasta nova, aplique primeiro a migration Inicial e faça o cadastro do capítulo 2. Não altere o saldo do ANEL-42. O laboratório criará peças próprias.

```bash
# Máquina
./m sql -c "SELECT id,code,balance FROM parts WHERE code='ANEL-42';"
```

Substitua o arquivo do modelo. Comece pelo vínculo entre `PartId` e `Part.Id`.

**Arquivo `src/Estoque/Inventory.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

sealed class Part
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public int Balance { get; set; }
    public List<Withdrawal> Withdrawals { get; } = [];
}

sealed class Withdrawal
{
    public int Id { get; set; }
    public int PartId { get; set; }
    public int Quantity { get; set; }
    public Guid Operation { get; set; }
}

sealed class Inventory(DbContextOptions<Inventory> options) : DbContext(options)
{
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<Withdrawal> Withdrawals => Set<Withdrawal>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var part = model.Entity<Part>();
        part.ToTable("parts", t => t.HasCheckConstraint("ck_balance", "balance >= 0"));
        part.HasKey(p => p.Id);
        part.Property(p => p.Id).HasColumnName("id");
        part.Property(p => p.Code).HasColumnName("code").HasMaxLength(40).IsRequired();
        part.HasIndex(p => p.Code).IsUnique().HasDatabaseName("ux_parts_code");
        part.Property(p => p.Balance).HasColumnName("balance");

        var movement = model.Entity<Withdrawal>();
        movement.ToTable("withdrawals", t => t.HasCheckConstraint("ck_quantity", "quantity > 0"));
        movement.Property(w => w.Id).HasColumnName("id");
        movement.Property(w => w.PartId).HasColumnName("part_id");
        movement.Property(w => w.Quantity).HasColumnName("quantity");
        movement.Property(w => w.Operation).HasColumnName("operation");
        movement.HasIndex(w => w.Operation).IsUnique().HasDatabaseName("ux_operation");
        movement.HasOne<Part>().WithMany(p => p.Withdrawals)
            .HasForeignKey(w => w.PartId).OnDelete(DeleteBehavior.Restrict);
    }
}
```

A coleção `Withdrawals` permite expressar uma consulta a partir da peça. A chave estrangeira existe na tabela de retiradas. O inteiro obrigatório exclui um vínculo nulo e a chave estrangeira impede apontar para uma peça inexistente. `Restrict` dificulta apagar o cadastro enquanto houver histórico dependente. Inicializar a coleção com `[]` permite usá-la em C#. Uma lista vazia em memória pode significar que as linhas ainda não foram carregadas.

Há dois identificadores. `Id` é a identidade interna do comprovante. `Operation` é a identidade que o balcão atribui ao pedido antes de enviá-lo. A restrição única impede gravar o mesmo pedido duas vezes. Lia e Mauro fizeram pedidos distintos, cada um com sua própria identidade. Qual restrição os impediria de gastar a mesma unidade?

```bash
# Máquina
./m dotnet restore src/Estoque
./m ef migrations add Historico
./m ef migrations script Inicial Historico --output /tmp/historico.sql
docker compose exec dev cat /tmp/historico.sql
```

Antes de aplicar, procure a criação de `withdrawals`, a referência a `parts`, a restrição de quantidade positiva e os índices. Se o script apagar e recriar `parts`, pare e compare o snapshot com o modelo. Isso não faz parte da mudança desejada.

```bash
# Máquina
./m ef database update
./m sql -c '\d withdrawals'
./m sql -c "SELECT id,code,balance FROM parts WHERE code='ANEL-42';"
```

O ID e o saldo devem ser os mesmos. Esta é uma prova de evolução com dados. Um teste que cria as duas tabelas juntas em uma base vazia poderia passar mesmo se o caminho de atualização perdesse linhas.

## Primeiro construa uma retirada que parece correta

A implementação desta etapa tem um defeito intencional. Use-a só na bancada. Vamos separar preparar de salvar para que o laboratório possa controlar o instante de cada decisão.

**Arquivo `src/Estoque/Debits.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Npgsql;

record Order(Guid Operation, int Quantity);

static class Debits
{
    public static async Task<IResult> Take(int id, Order order, Inventory db, CancellationToken ct)
    {
        if (order.Operation == Guid.Empty || order.Quantity <= 0) return Results.BadRequest();
        var part = await db.Parts.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (part is null) return Results.NotFound();
        if (part.Balance < order.Quantity) return Results.Conflict();
        Prepare(db, part, order);
        return await Save(db, ct) ? Results.NoContent() : Results.Conflict();
    }

    public static void Prepare(Inventory db, Part part, Order order)
    {
        part.Balance -= order.Quantity;
        db.Withdrawals.Add(new Withdrawal
        {
            PartId = part.Id, Operation = order.Operation, Quantity = order.Quantity
        });
    }

    public static async Task<bool> Save(Inventory db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_operation" })
        {
            return false;
        }
    }
}
```

Percorra uma retirada válida linha por linha. A consulta ao banco traz uma entidade rastreada. `Prepare` altera a propriedade e registra um novo objeto em `Withdrawals`. Até aqui o saldo persistido não caiu. `SaveChangesAsync` detecta as mudanças e envia as escritas. Com o provedor relacional, as mudanças de uma chamada são [transacionais por padrão](https://learn.microsoft.com/en-us/ef/core/saving/transactions). Se a gravação do comprovante falhar, a redução não deve ficar sozinha.

Uma repetição da mesma operação recebe conflito. O código não tenta reconstruir um recibo anterior. Para isso seria preciso guardar e comparar os dados da intenção original e definir a resposta de repetição. O Pauta exercitou essa distinção no contrato HTTP.

## Monte dois balcões sem depender de sorte

Iniciar dois comandos com `&` não assegura que ambos tenham lido antes do primeiro salvamento. Podemos controlar a ordem em C# sem pedir que uma pessoa digite mais depressa.

| Instante | Lia | Mauro |
| --- | --- | --- |
| 1 | Abre uma conexão | Abre outra conexão |
| 2 | Lê 1 | Lê 1 |
| 3 | Aguarda o fim das duas leituras | Aguarda o fim das duas leituras |
| 4 | Prepara 0 e um comprovante | Prepara 0 e outro comprovante |
| 5 | Tenta gravar | Tenta gravar |

Localize o primeiro `Task.WhenAll`. Quando ele termina, nenhuma escrita dos dois balcões começou. Já temos as duas cópias que queríamos. Depois dessa barreira, até duas gravações em sequência expõem o defeito.

**Arquivo `src/Estoque/Race.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

static class Race
{
    public static async Task Run(IServiceProvider services)
    {
        await using var setup = services.CreateAsyncScope();
        var seed = setup.ServiceProvider.GetRequiredService<Inventory>();
        var part = new Part { Code = $"LAB-{Guid.NewGuid():N}", Balance = 1 };
        seed.Parts.Add(part);
        await seed.SaveChangesAsync();

        await using var left = services.CreateAsyncScope();
        await using var right = services.CreateAsyncScope();
        var a = left.ServiceProvider.GetRequiredService<Inventory>();
        var b = right.ServiceProvider.GetRequiredService<Inventory>();
        await a.Database.OpenConnectionAsync();
        await b.Database.OpenConnectionAsync();
        var pidA = await Session(a);
        var pidB = await Session(b);
        if (pidA == pidB) throw new Exception("Esperava duas conexões.");

        var reads = await Task.WhenAll(
            a.Parts.SingleAsync(p => p.Id == part.Id),
            b.Parts.SingleAsync(p => p.Id == part.Id));
        if (reads.Any(p => p.Balance != 1)) throw new Exception("Saldo inicial inesperado.");
        Console.WriteLine($"Sessões {pidA} e {pidB} leram 1. Peça {part.Id}.");

        Debits.Prepare(a, reads[0], new Order(Guid.NewGuid(), 1));
        Debits.Prepare(b, reads[1], new Order(Guid.NewGuid(), 1));
        a.ChangeTracker.DetectChanges();
        Console.WriteLine($"Antes de salvar: {a.Entry(reads[0]).State}");
        var accepted = await Task.WhenAll(
            Debits.Save(a, CancellationToken.None),
            Debits.Save(b, CancellationToken.None));

        var result = await seed.Parts.Where(p => p.Id == part.Id)
            .Select(p => new { p.Balance, Count = p.Withdrawals.Count,
                Total = p.Withdrawals.Sum(w => w.Quantity) }).SingleAsync();
        var ok = accepted.Count(v => v);
        Console.WriteLine($"Aceitas={ok} saldo={result.Balance} retiradas={result.Count} total={result.Total}");
        if (ok != 2 || result.Balance != 0 || result.Count != 2 || result.Total != 2)
            throw new Exception("A perda esperada não foi reproduzida.");
    }

    private static Task<int> Session(Inventory db) => db.Database
        .SqlQuery<int>($"""SELECT pg_backend_pid() AS "Value" """).SingleAsync();
}
```

- Cada escopo de dependências recebe um contexto próprio. Mantemos duas conexões abertas e comparamos `pg_backend_pid()`, o identificador da sessão no servidor. Assim uma conexão devolvida ao pool cedo demais não mascara o teste.
- `DetectChanges` antecipa a comparação dos valores atuais com os originais para observar `Modified`. O EF costuma fazê-la ao salvar. Veja [como o rastreamento funciona](https://learn.microsoft.com/en-us/ef/core/change-tracking/).
- O código controla duas tentativas que já viram saldo suficiente. Usa os mesmos métodos de preparação e persistência da rota. Ele não passa pela rede HTTP nessa disputa.
- O contexto de preparação ainda conhece um objeto com saldo inicial 1. A leitura final projeta valores diretamente do banco. Devolver o objeto que ficou guardado no início comprometeria a prova.

Ligue a rota e o modo de experimento à aplicação. O `return` encerra o programa depois da prova, antes de abrir uma porta.

**Em `src/Estoque/Program.cs`, substitua**

```csharp
app.MapCatalog();
app.Run();
```

**Por**

```csharp
app.MapCatalog();
app.MapPost("/pecas/{id:int}/retiradas", Debits.Take);
if (app.Environment.IsDevelopment() && app.Configuration["Experimento"] == "disputa")
{
    await Race.Run(app.Services);
    return;
}
app.Run();
```

## Leia os parâmetros que explicam a perda

```bash
# Máquina
./m build -warnaserror
docker compose exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=disputa
```

O argumento depois de `--` entra na configuração do programa. O modo de experimento só é escolhido em Development. Anote o ID impresso depois de “Peça”. Procure no log um comando com esta forma. Os nomes dos parâmetros podem variar.

```sql
UPDATE parts SET balance = @p0
WHERE id = @p1;
```

O programa calculou zero nos dois contextos. Cada escrita envia esse zero já calculado. O segundo comando só pede que a peça exista com aquele ID. Quando chega sua vez, a linha continua lá.

```text
Antes de salvar: Modified
Aceitas=2 saldo=0 retiradas=2 total=2
```

**O teste desta etapa confirma a presença do defeito.** Uma exceção se o resultado for diferente obriga a explicar por que a experiência mudou. No próximo capítulo trocaremos o critério de sucesso.

Para repetir, acrescente o comando e a descrição ao script.

**Em `m`, substitua**

```sh
    ef) compose_exec dev dotnet ef "$@" --project src/Estoque ;;
    help|-h|--help)
```

**Por**

```sh
    ef) compose_exec dev dotnet ef "$@" --project src/Estoque ;;
    race) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=disputa ;;
    help|-h|--help)
```

**Em `m`, substitua**

```sh
  ef [comando]        Executar dotnet ef no projeto Estoque
HELP
```

**Por**

```sh
  ef [comando]        Executar dotnet ef no projeto Estoque
  race                Disputar uma peça com duas conexões
HELP
```

```bash
# Máquina
./m help
./m race
./m sql -c 'SELECT p.id,p.balance,count(w.id) AS recibos,sum(w.quantity) AS saidas
FROM parts p JOIN withdrawals w ON w.part_id=p.id
GROUP BY p.id ORDER BY p.id DESC LIMIT 5;'
```

Cada rodada cria outra peça com prefixo `LAB-` e deixa o histórico para inspeção. Localize a linha pelo ID. Em um banco compartilhado, o maior ID não é uma maneira confiável de descobrir qual peça você acabou de usar.

## Exercício · A hipótese da transação

Um colega quer adicionar uma transação apenas em torno de `SaveChangesAsync`. Outro quer trocar a restrição de saldo para `balance > 0`. Qual ideia protege a última retirada válida?

**Resposta comentada.** A primeira mantém a leitura e a decisão fora da escrita, e o salvamento já reúne as mudanças atomicamente. Cada uma das duas transações pode confirmar uma operação inteira baseada em uma leitura velha. A segunda proíbe vender a última unidade até quando só há um comprador. O predicado de gravação precisa testar alguma informação que possa ter mudado entre a leitura e a escrita.

## O fechamento do turno

Antes de consultar o saldo final, escreva uma igualdade com o saldo de abertura, a soma das retiradas e o que sobrou. O resultado de hoje caberia nela?

**Resposta comentada.** O saldo inicial precisa ser igual ao restante somado às saídas, pois o ensaio não inclui entradas. Um deveria ser igual a zero mais dois. A contradição existe mesmo com saldo não negativo. Proibir saldos abaixo de zero não resolve a perda de uma das atualizações.

**A seguir** · [A versão que o banco viu](04%20-%20A%20vers%C3%A3o%20que%20o%20banco%20viu.md)
