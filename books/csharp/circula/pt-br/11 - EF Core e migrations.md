# 11. EF Core, migrations e o adaptador PostgreSQL

Você acabou de criar uma tabela na sua bancada. Outra pessoa abre o mesmo código num banco vazio. Como ela vai obter as mesmas colunas e restrições? Vamos guardar no projeto as mudanças necessárias para que os bancos cheguem à mesma estrutura.

## Mapa do capítulo

- Configurar o provider Npgsql e reconstruir o schema versionado.
- Manter EF Core dentro do adaptador e controlar o ciclo do DbContext.
- Executar o mesmo contrato HTTP com dados persistentes.

## Quem depende de quem

`DbContext` guarda a configuração, traduz consultas e acompanha mudanças de entidades. O provider Npgsql liga o EF Core ao PostgreSQL. Ao preservar os contratos da aplicação, a API continua usando `CatalogUseCases` e `CirculationUseCases`. Apenas a composição e os adaptadores mudam.

Em um escopo HTTP, os dois adaptadores usam o mesmo contexto scoped. Um contexto tem estado interno e não deve executar operações concorrentes em threads diferentes. Cada requisição recebe o seu. Abra outro contexto quando precisar realizar trabalho realmente paralelo, e examine se vale a pena, pois cada operação usa recursos do pool e do banco.

## Dependências e mapeamento

Na máquina, reabra `docker compose exec dev bash` depois da mudança do Compose. Na raiz `/work`, rode os comandos abaixo. Os comandos `dotnet tool` mantêm a versão de `dotnet-ef` no manifesto da solução. EF Core e o provider usam a série 10. A referência direta a Relational mantém o runtime do EF Core no mesmo patch usado pela ferramenta de migrations. A dependência Design está no projeto de inicialização porque é ele que a ferramenta executa para descobrir a configuração.

```bash
# dev A
dotnet add src/Circula.Infrastructure package Npgsql.EntityFrameworkCore.PostgreSQL --version 10.0.4
dotnet add src/Circula.Infrastructure package Microsoft.EntityFrameworkCore.Relational --version 10.0.16
dotnet add src/Circula.Api package Microsoft.EntityFrameworkCore.Design --version 10.0.16
dotnet new tool-manifest
dotnet tool install dotnet-ef --version 10.0.16
```

Consegue traduzir a primeira linha para a máquina sem criar outra opção no script? Ela fica `./m dotnet add src/Circula.Infrastructure package Npgsql.EntityFrameworkCore.PostgreSQL --version 10.0.4`. Confira no editor qual `.csproj` recebeu a dependência. Se o pacote já está lá, prossiga.

**Arquivo `src/Circula.Infrastructure/CirculaDb.cs`**

```csharp
using Circula.Domain.Catalog;
using Circula.Domain.Circulation;
using Microsoft.EntityFrameworkCore;

namespace Circula.Infrastructure;

public sealed class CirculaDb(DbContextOptions<CirculaDb> options) : DbContext(options)
{
    public const string ActiveLoanIndex = "ux_loans_active_book";
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Loan> Loans => Set<Loan>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var book = model.Entity<Book>();
        book.ToTable("books");
        book.HasKey(item => item.Id);
        book.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        book.Property(item => item.Title).HasColumnName("title").HasMaxLength(200).IsRequired();

        var loan = model.Entity<Loan>();
        loan.ToTable("loans", table => table.HasCheckConstraint(
            "ck_loans_return_after_borrow", "returned_at >= borrowed_at"));
        loan.HasKey(item => item.Id);
        loan.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        loan.Property(item => item.BookId).HasColumnName("book_id");
        loan.Property(item => item.MemberCode).HasColumnName("member_code").HasMaxLength(30).IsRequired();
        loan.Property(item => item.BorrowedAt).HasColumnName("borrowed_at").HasPrecision(6);
        loan.Property(item => item.ReturnedAt).HasColumnName("returned_at").HasPrecision(6);
        loan.Ignore(item => item.IsActive);
        loan.HasOne<Book>().WithMany().HasForeignKey(item => item.BookId)
            .OnDelete(DeleteBehavior.Restrict);
        loan.HasIndex(item => item.BookId, ActiveLoanIndex)
            .HasDatabaseName(ActiveLoanIndex).IsUnique().HasFilter("returned_at IS NULL");
        loan.HasIndex(item => item.BookId, "ix_loans_book")
            .HasDatabaseName("ix_loans_book");
    }
}
```

O EF materializa o domínio pelo mapeamento. A coluna de devolução aceita null e o `CHECK` impede datas que antecedem a retirada. No SQL um `CHECK` rejeita `FALSE`, e a expressão com `NULL` produz *unknown*. Mantemos um índice sem filtro para o histórico e para verificações da chave estrangeira. O índice parcial tem uma função adicional, que é preservar a regra de empréstimo ativo.

## Observe a escrita no catálogo

Aqui o adaptador recebe um `Book` que o caso de uso já validou. `db.Books.Add(book)` coloca a entidade no rastreador com estado `Added`. Em `SaveChangesAsync` o provider envia o `INSERT`. A requisição só devolve `201` depois que a escrita é concluída. Para ver esse caminho de fora, o primeiro teste deste capítulo vai criar um exemplar por HTTP e ler a linha gravada com `psql`.

**Arquivo `src/Circula.Infrastructure/Catalog/PostgresBookStore.cs`**

```csharp
using Circula.Application.Catalog;
using Circula.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Circula.Infrastructure.Catalog;

public sealed class PostgresBookStore(CirculaDb db) : IBookStore
{
    public Task<Book[]> ListAsync(int offset, int limit, CancellationToken ct) =>
        db.Books.AsNoTracking().OrderBy(book => book.Id).Skip(offset).Take(limit).ToArrayAsync(ct);

    public Task<Book?> FindAsync(Guid id, CancellationToken ct) =>
        db.Books.AsNoTracking().SingleOrDefaultAsync(book => book.Id == id, ct);

    public async Task AddAsync(Book book, CancellationToken ct)
    {
        db.Books.Add(book);
        await db.SaveChangesAsync(ct);
    }
}
```

## Encaminhe as decisões de empréstimo ao banco

Compare os dois adaptadores. O catálogo cadastra um exemplar com `SaveChangesAsync`. O adaptador de empréstimos também precisa distinguir a ausência do exemplar de uma disputa por uma retirada ativa. A consulta de existência ajuda a dar a resposta `404`. A exclusividade é verificada no INSERT pelo índice parcial. O caminho de devolução usa uma única instrução condicional que permite observar quantas linhas mudaram.

**Arquivo `src/Circula.Infrastructure/Circulation/PostgresLoanStore.cs`**

```csharp
using Circula.Application.Circulation;
using Circula.Domain.Circulation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Circula.Infrastructure.Circulation;

public sealed class PostgresLoanStore(CirculaDb db) : ILoanStore
{
    public Task<LoanReceipt?> FindAsync(Guid id, CancellationToken ct) =>
        db.Loans.AsNoTracking().Where(loan => loan.Id == id)
            .Select(loan => new LoanReceipt(loan.Id, loan.BookId, loan.BorrowedAt, loan.ReturnedAt))
            .SingleOrDefaultAsync(ct);

    public async Task<BorrowResult> TryBorrowAsync(Loan loan, CancellationToken ct)
    {
        if (!await db.Books.AnyAsync(book => book.Id == loan.BookId, ct))
            return new BorrowResult(BorrowStatus.MissingBook);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.Loans.Add(loan);
        try
        {
            await db.SaveChangesAsync(ct);

            // A inserção pode ter esperado outra transação devolver o exemplar.
            var outOfOrder = await db.Loans.AnyAsync(existing =>
                existing.BookId == loan.BookId && existing.ReturnedAt > loan.BorrowedAt, ct);
            if (outOfOrder)
            {
                await transaction.RollbackAsync(ct);
                db.Entry(loan).State = EntityState.Detached;
                return new BorrowResult(BorrowStatus.InvalidClock);
            }

            await transaction.CommitAsync(ct);
            return new BorrowResult(BorrowStatus.Created, LoanReceipt.From(loan));
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: CirculaDb.ActiveLoanIndex
        })
        {
            db.Entry(loan).State = EntityState.Detached;
            return new BorrowResult(BorrowStatus.AlreadyBorrowed);
        }
    }

    public async Task<ReturnStatus> ReturnAsync(Guid loanId, DateTimeOffset now, CancellationToken ct)
    {
        var changed = await db.Loans
            .Where(loan => loan.Id == loanId && loan.ReturnedAt == null && loan.BorrowedAt <= now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(loan => loan.ReturnedAt, now), ct);

        if (changed == 1)
            return ReturnStatus.Returned;

        var loan = await FindAsync(loanId, ct);
        if (loan is null)
            return ReturnStatus.MissingLoan;

        return loan.ReturnedAt.HasValue ? ReturnStatus.Returned : ReturnStatus.InvalidClock;
    }
}
```

O Catálogo atual não tem operação de exclusão. O `AnyAsync` dá um `404` legível para exemplar inexistente e a FK segue protegendo a referência. O `SaveChangesAsync` envia o INSERT e o índice decide qual requisição ganha. O filtro da exceção usa o SQLSTATE e o nome específico do índice. Um problema de conexão ou uma colisão em outra chave continua subindo para o handler de exceções. Após a violação esperada, o estado `Detached` impede que o mesmo contexto tente salvar novamente a entidade rejeitada.

O que acontece se o relógio recuar? A **transação** mantém a inserção provisória até a decisão. `SaveChangesAsync` envia o comando ao banco. Aqui ainda falta confirmar a transação com `CommitAsync`. Durante a inserção, o índice pode ter esperado outra operação encerrar o empréstimo anterior. Por isso fazemos a consulta de horários **depois** da inserção. Se uma devolução do exemplar ocorreu depois da hora proposta, `RollbackAsync` desfaz a escrita e `Detached` retira a entidade do rastreador. No capítulo 13 vamos acompanhar essa espera em duas sessões.

A devolução usa um único `UPDATE` condicional. Quando retorna zero, buscamos o empréstimo para distinguir ausência, devolução já registrada e relógio incoerente. O `UPDATE` identifica o empréstimo, então a repetição de uma devolução antiga nunca encerra um empréstimo novo do mesmo exemplar. `ExecuteUpdateAsync` executa diretamente no banco e não atualiza entidades já rastreadas. Nesse fluxo as consultas do recibo são projetadas e sem rastreamento.

## Ative o adaptador no host

**Arquivo `src/Circula.Api/Program.cs`**

```csharp
using Circula.Api;
using Circula.Application.Catalog;
using Circula.Application.Circulation;
using Circula.Infrastructure;
using Circula.Infrastructure.Catalog;
using Circula.Infrastructure.Circulation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Circula")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Circula.");

builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<CirculaDb>(options => options.UseNpgsql(connection));
builder.Services.AddScoped<IBookStore, PostgresBookStore>();
builder.Services.AddScoped<ILoanStore, PostgresLoanStore>();
builder.Services.AddScoped<CatalogUseCases>();
builder.Services.AddScoped<CirculationUseCases>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapCatalog(secure: false);
app.Run();
```

A partir deste capítulo, `ConnectionStrings__Circula` vem do serviço `dev` e usa `postgres` como host. O endereço `127.0.0.1` aqui levaria de volta ao próprio container de desenvolvimento. Em uma pasta que você construiu passo a passo, gere a primeira migration abaixo. Se estiver usando o projeto pronto, pule os dois comandos `migrations add` e a edição do índice. Os arquivos já estão na solução.

```bash
# dev A
dotnet ef migrations add InitialCreate --project src/Circula.Infrastructure --startup-project src/Circula.Api --output-dir Migrations
dotnet ef database update --project src/Circula.Infrastructure --startup-project src/Circula.Api
dotnet ef migrations list --project src/Circula.Infrastructure --startup-project src/Circula.Api
dotnet test Circula.slnx
```

**Uma armadilha depois de gerar a migration.** O primeiro comando compila a aplicação para descobrir o modelo e, em seguida, escreve novos arquivos C#. A DLL dessa compilação ainda não conhece os arquivos que acabaram de nascer. Se você acrescentar `--no-build` à atualização logo depois de `migrations add`, poderá consultar uma versão que nem contém `InitialCreate`. Antes de tentar gerar a migration de novo, procure os arquivos em `Migrations` e repita o `database update` completo, com compilação. Confira a lista e o histórico. No segundo índice vale o mesmo cuidado.

### Qual projeto o EF usa?

O EF precisa localizar as migrations e construir a aplicação para obter a configuração. `--project` aponta para o projeto que recebe os arquivos. `--startup-project` escolhe o host que registra o contexto. Confira o histórico mais uma vez, agora a partir da máquina.

```bash
# Máquina
docker compose exec dev dotnet ef migrations list --project src/Circula.Infrastructure --startup-project src/Circula.Api
```

Esses dois caminhos se repetem na criação, na aplicação e na consulta. Deixe a operação livre e acrescente os caminhos uma vez.

**Acrescente em `m`**

```sh
    ef)     dev dotnet ef "$@" --project src/Circula.Infrastructure \
                --startup-project src/Circula.Api ;;
```

**Ajuda de `m`**

```text
  ef [argumentos]         Usar o EF com Infrastructure e a API
```

Rode `./m ef migrations list` na máquina e compare os nomes. Na próxima vez que precisar aplicar o esquema, use `./m ef database update`. Para experimentar outro host ou passar opções à aplicação depois de `--`, use `./m dotnet ef` com os argumentos completos. Se já gerou `InitialCreate`, prossiga sem criá-la de novo.

### Observe a primeira migration e a linha gravada

Em um banco vazio, o primeiro `database update` pode registrar um erro ao consultar `__EFMigrationsHistory` antes de criar essa tabela. Confira o resultado completo. Neste laboratório, a execução prossegue com `Applying migration` e `Done.`. Exija que o comando termine com sucesso e que `migrations list` mostre `InitialCreate` aplicada. Se parar no erro, confira a porta, o banco e as permissões antes de continuar.

No projeto de referência, restaure a ferramenta com `dotnet tool restore` e execute a linha `dotnet ef database update` do bloco acima. O serviço `dev` já fornece o ambiente `Development`. Para observar uma mudança por vez, construa a versão deste capítulo em outra pasta e use um banco separado.

Na montagem do zero, `migrations add InitialCreate` gera a migration e o snapshot em `src/Circula.Infrastructure/Migrations`. Revise os arquivos gerados e adicione-os ao Git do projeto do Circula. Repetir a construção em outro checkout com os arquivos preservados requer `dotnet tool restore` e `database update`. Use `migrations add` para criar uma mudança nova de schema. Aplicar a mesma migration duas vezes consulta o histórico e evita duplicar o trabalho. O host Web não migra o banco no startup. Em produção o deploy controla esse passo separadamente.

Em **dev A**, inicie a API.

```bash
# dev A
dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://0.0.0.0:5086
```

O capítulo 10 encerrou as duas sessões. Deixe a API rodando em A. Abra outro terminal da **máquina** na pasta `circula/` e entre no mesmo container.

```bash
# Máquina, terminal B
docker compose exec dev bash
```

Em **dev B**, faça **um** cadastro e guarde o ID. Se repetir esse POST depois de reiniciar, criará outro exemplar e perderá a oportunidade de testar a persistência do primeiro.

```bash
# dev B
BASE=http://127.0.0.1:5086
BOOK_ID=$(curl -fsS -H 'Content-Type: application/json' \
  -d '{"title":"O mapa da lua"}' "$BASE/books" | jq -er '.id')
curl -i "$BASE/books/$BOOK_ID"
```

Antes de emprestar, observe a linha que a API acabou de inserir.

```bash
# Máquina
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula -d circula \
  -c 'SELECT id, title FROM books ORDER BY id'
```

Compare o ID e o título com o JSON. Reinicie apenas o processo A. Em B, repita `curl -i "$BASE/books/$BOOK_ID"` e confira o `200`. No capítulo 9B, a mesma experiência terminou em `404`. Mantenha `BASE` e `BOOK_ID` em B. Retome o bloco do capítulo 9B a partir de `LOAN_ID=$(curl ...` e siga até consultar o recibo. Assim você testa o banco com o mesmo exemplar, sem cadastrá-lo de novo.

### Gere uma segunda migration sem apagar os dados

Pare a API. Em `CirculaDb.cs`, acrescente esta configuração no fim de `OnModelCreating`, depois dos índices que já existem. Ela cria um índice para buscar empréstimos por horário de retirada, a ordenação que vamos inspecionar no próximo capítulo.

```csharp
loan.HasIndex(item => item.BorrowedAt)
    .HasDatabaseName("ix_loans_borrowed_at");
```

```bash
# dev A
dotnet ef migrations add IndexLoansByBorrowedAt \
  --project src/Circula.Infrastructure --startup-project src/Circula.Api --output-dir Migrations
dotnet ef database update --project src/Circula.Infrastructure --startup-project src/Circula.Api
dotnet ef database update --project src/Circula.Infrastructure --startup-project src/Circula.Api
```

Volte ao terminal da máquina para consultar o histórico.

```bash
# Máquina
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula -d circula \
  -c 'SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY "MigrationId"' \
  -c "SELECT indexname FROM pg_indexes WHERE tablename = 'loans' AND indexname = 'ix_loans_borrowed_at'" \
  -c 'SELECT count(*) AS exemplares FROM books'
```

De volta a `dev`, confira se o modelo que vai para a próxima etapa corresponde ao snapshot.

```bash
# dev A
dotnet ef migrations has-pending-model-changes --project src/Circula.Infrastructure --startup-project src/Circula.Api
```

Essa verificação compara o código ao snapshot. O histórico consultado no banco responde a outra pergunta, quais migrations foram aplicadas ali.

A nova migration é gerada a partir da diferença entre o mapeamento atual e o snapshot anterior. Abra o método `Up` para encontrar a criação do índice e o `Down` para ver a remoção correspondente. A primeira atualização registra as alterações no histórico. A segunda consulta o histórico e não repete a criação. Confira as duas migrations, um único índice com esse nome e o exemplar preservado. Em uma tabela pequena, o planner ainda pode preferir uma leitura sequencial. O índice prepara um caminho alternativo, que o banco decide quando usar.

[CLI do EF Core](https://learn.microsoft.com/ef/core/cli/dotnet) · [Provider Npgsql 10](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL/10.0.4) · [ExecuteUpdate](https://learn.microsoft.com/ef/core/saving/execute-insert-update-delete)
