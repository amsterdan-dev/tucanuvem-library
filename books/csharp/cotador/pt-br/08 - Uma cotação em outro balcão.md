# 8. Uma cotação em outro balcão

Joana fez o orçamento no balcão da frente. O cliente voltou pelo depósito com o número anotado num papel. A tentativa de demonstrar a consulta com um dicionário estático convenceu pouca gente. Os dois balcões podiam estar observando o mesmo objeto.

Vamos gravar o orçamento, encerrar o contexto que o gravou e consultá-lo em outro. Este capítulo começa com o `DbContext` do EF Core usado diretamente. A próxima mudança precisa mostrar o que uma camada extra acrescentaria.

## Um banco pequeno que executa SQL

Escolhemos SQLite para observar consultas relacionais, restrições e transações sem administrar outro serviço na bancada. O provedor é o mesmo nos testes e na API deste livro. O [guia de estratégias de teste do EF Core](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy) explica os riscos de deduzir o comportamento de um banco a partir de outro. Se mudar o produto para PostgreSQL, repita os experimentos nele.

**Em `src/Freight/Freight.csproj`, substitua**

```xml
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

**Por**

```xml
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.16" />
  </ItemGroup>
</Project>
```

O construtor público da cotação recebe uma oferta e cria uma identidade. Ao ler uma linha existente, o EF precisa reconstituir os dados gravados. Dê a ele um construtor privado sem parâmetros. `null!` suprime a advertência do compilador na inicialização de `Carrier`. O mapeamento preenche a propriedade ao materializar a linha. Esse recurso por si só não valida um valor em tempo de execução.

**Em `src/Freight/Quote.cs`, substitua**

```csharp
    public int Cents { get; private set; }
    public Status Status { get; private set; }

    public Quote(Offer offer)
```

**Por**

```csharp
    public int Cents { get; private set; }
    public Status Status { get; private set; }

    private Quote() { Carrier = null!; }

    public Quote(Offer offer)
```

**Arquivo `src/Freight/Ledger.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

namespace Freight;

public sealed class Ledger(DbContextOptions<Ledger> options) : DbContext(options)
{
    public DbSet<Quote> Quotes => Set<Quote>();
}
```

Uma instância de `Ledger` mantém o acompanhamento das entidades durante uma operação. O `DbSet` oferece o ponto de partida para consultar e registrar cotações. Até aqui não há um repositório escrito por nós.

## Dois contextos, uma conexão

Cada teste abrirá uma conexão SQLite em memória. O banco existe enquanto a conexão permanece aberta. Quem possui a conexão é o laboratório. Podemos descartar um contexto, criar outro e ler o mesmo banco. Encerrar o laboratório descarta os dados sem deixar uma caixa de outro teste para trás.

**Arquivo `tests/Checks/Lab.cs`**

```csharp
using System.Data.Common;
using Freight;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

public sealed class Lab : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    public readonly Probe Sql = new();

    public Lab()
    {
        connection.Open();
        using var db = Open();
        db.Database.EnsureCreated();
        Sql.Commands.Clear();
    }

    public Ledger Open() => new(new DbContextOptionsBuilder<Ledger>()
        .UseSqlite(connection).AddInterceptors(Sql).Options);

    public void Dispose() => connection.Dispose();
}

public sealed class Probe : DbCommandInterceptor
{
    public List<string> Commands { get; } = [];

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData data, InterceptionResult<DbDataReader> result)
    {
        Commands.Add(command.CommandText);
        return result;
    }
}
```

`EnsureCreated` cria a estrutura em um banco novo. O método não atualiza esquemas existentes. Usaremos bancos descartáveis e um arquivo novo na API. Uma aplicação com dados para conservar exigiria uma política de migrações. A sonda implementa [interceptação de comandos do EF Core](https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/interceptors). Ela registra o texto dos comandos síncronos que abrem um leitor de dados. Essa observação é deliberadamente estreita. Não serve para contar todas as operações do servidor.

**Arquivo `tests/Checks/StorageTests.cs`**

```csharp
using Freight;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class StorageTests
{
    [Fact]
    public void OutraSessaoEncontraOMesmoPreco()
    {
        using var lab = new Lab();
        var quote = new Quote(new Offer("norte", 1321));
        using (var write = lab.Open())
        {
            write.Quotes.Add(quote);
            Assert.Equal(1, write.SaveChanges());
        }

        lab.Sql.Commands.Clear();
        using var read = lab.Open();
        var stored = read.Quotes.AsNoTracking().Single(q => q.Id == quote.Id);
        Assert.NotSame(quote, stored);
        Assert.Equal(("norte", 1321, Status.Pending), (stored.Carrier, stored.Cents, stored.Status));
        Assert.Contains("WHERE", Assert.Single(lab.Sql.Commands));
    }

    [Fact]
    public void AdicionarNaoBasta()
    {
        using var lab = new Lab();
        using (var write = lab.Open())
            write.Quotes.Add(new Quote(new Offer("sul", 1350)));
        using var read = lab.Open();
        Assert.Empty(read.Quotes.ToList());
    }
}
```

```bash
# Máquina
./m build -warnaserror
./m only StorageTests
./m test
```

Confirme 35 casos. O primeiro verifica identidade por chave, dados e instâncias distintas. A sonda começa limpa antes da consulta. `AsNoTracking` sinaliza que basta ler. O segundo experimento mostra que `Add` muda o estado em memória e que descartar o contexto sem `SaveChanges` não grava o pedido.

## Exercício · Uma prova que seria fácil falsificar

Imagine que o primeiro teste repetisse `Find` no mesmo contexto da gravação. O que poderia acontecer se alguém removesse `SaveChanges`?

**Resposta comentada.** A busca pela chave poderia devolver a entidade que o próprio contexto acompanha. Outro balcão não conseguiria encontrá-la. Retire a gravação no nosso teste, preservando a consulta no segundo contexto. A leitura deve fracassar por ausência da linha. Reponha a gravação e confirme a suíte.

**A seguir** · [As mesmas duas linhas](09%20-%20As%20mesmas%20duas%20linhas.md)
