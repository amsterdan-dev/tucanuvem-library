# 6. O pedido e a obrigação de enviar

O atendente encerra a consulta e grava o pedido. Antes que consiga colocá-lo numa fila, falta energia. O histórico dirá que a clínica assumiu um compromisso. De onde a central recuperará o trabalho?

Vamos registrar o pedido e a obrigação de publicar na **mesma transação local**. Essa é a ideia da [Transactional Outbox, descrita por Chris Richardson](https://microservices.io/patterns/data/transactional-outbox.html). Nossa tabela de saída começa no mesmo arquivo SQLite de `pedidos`.

## Defina o instante em que vale o aceite

Instale o provedor SQLite no projeto que executa os comandos SQL. Aponte o arquivo para o volume persistente. O próximo `up` aplica a nova variável de ambiente.

**Em `src/Fluxo/Fluxo.csproj`, substitua**

```xml
  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.Http.Resilience" Version="10.11.1" />
  </ItemGroup>
</Project>
```

**Por**

```xml
  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.Http.Resilience" Version="10.11.1" />
    <PackageReference Include="Microsoft.Data.Sqlite" Version="10.0.16" />
  </ItemGroup>
</Project>
```

**Em `compose.yaml`, substitua**

```yaml
    environment:
      ASPNETCORE_ENVIRONMENT: Development
    volumes:
      - .:/work
```

**Por**

```yaml
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ArquivoAvisos: /state/student/avisos.db
    volumes:
      - .:/work
```

`Registrar` rejeita uma intenção inválida e tenta inserir pelo ID. Se a linha existe, o mesmo conteúdo significa repetição. Trocar o texto ou o contrato de envio é um erro. Para um novo pedido, congelamos em JSON a versão 1 do evento com os dados aceitos naquele instante. Uma alteração futura do cadastro não deve reescrever um aviso antigo.

### O banco pode aceitar um comando sem inserir uma linha?

Imagine Nina olhando a tela de pedidos. A consulta está lá e a fila de publicação está vazia. A chave estrangeira ajuda a explicar o que aconteceu? Ela exige que toda saída aponte para um pedido. Um pedido sozinho ainda satisfaz essa regra.

Há dois zeros com sentidos diferentes na operação. Na primeira inserção, o próprio comando pede que o banco ignore uma chave repetida. Se houver uma linha igual, o trabalho já foi aceito. Na segunda inserção, acabamos de criar um pedido e precisamos criar exatamente uma obrigação de enviar. Confira a contagem que `ExecuteNonQuery` devolve antes de autorizar o `Commit`. Um zero aqui exige interromper o registro e desfazer o pedido ao sair da transação.

Um teste vai provocar esse segundo zero sem derrubar o banco. No SQLite, um gatilho pode executar [`RAISE(IGNORE)`](https://www.sqlite.org/lang_createtrigger.html#the_raise_function) para abandonar a inserção sem desfazer o que veio antes. O outro gatilho usa `ABORT`, que avisa o programa com um erro. Essa diferença importa. Uma aplicação que só espera uma exceção do banco passaria pelo segundo teste e ainda poderia deixar Nina sem aviso no primeiro.

**Arquivo `src/Fluxo/Banco.cs`**

```csharp
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Fluxo;

public sealed record Evento(int Versao, Aviso Aviso);
public sealed record Pendente(Guid Id, string Corpo);

public sealed partial class Banco(string arquivo)
{
    public SqliteConnection Abrir()
    {
        var opcoes = new SqliteConnectionStringBuilder
        {
            DataSource = arquivo, Pooling = false, ForeignKeys = true
        };
        var db = new SqliteConnection(opcoes.ToString());
        db.Open();
        return db;
    }

    public Banco Preparar()
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS pedidos(
                id TEXT PRIMARY KEY, texto TEXT NOT NULL, seguro INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS saida(
                id TEXT PRIMARY KEY REFERENCES pedidos(id),
                corpo TEXT NOT NULL, publicado INTEGER NOT NULL DEFAULT 0
            );
            """;
        cmd.ExecuteNonQuery();
        return this;
    }

    public bool Registrar(Aviso aviso)
    {
        if (aviso.Id == Guid.Empty || string.IsNullOrWhiteSpace(aviso.Texto))
            throw new ArgumentException("Aviso inválido.");
        using var db = Abrir();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO pedidos VALUES ($id,$texto,$seguro)
            ON CONFLICT(id) DO NOTHING
            """;
        cmd.Parameters.AddWithValue("$id", aviso.Id.ToString());
        cmd.Parameters.AddWithValue("$texto", aviso.Texto);
        cmd.Parameters.AddWithValue("$seguro", aviso.ComChave);
        if (cmd.ExecuteNonQuery() == 0)
        {
            cmd.CommandText = "SELECT 1 FROM pedidos WHERE id=$id AND texto=$texto AND seguro=$seguro";
            if (cmd.ExecuteScalar() is null) throw new InvalidOperationException("ID reutilizado.");
            return false;
        }

        cmd.CommandText = "INSERT INTO saida(id,corpo) VALUES ($id,$corpo)";
        cmd.Parameters.AddWithValue("$corpo", JsonSerializer.Serialize(new Evento(1, aviso)));
        if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Saída ausente.");
        tx.Commit();
        return true;
    }

    public Pendente? Proximo()
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT id,corpo FROM saida WHERE publicado=0 ORDER BY rowid LIMIT 1";
        using var linha = cmd.ExecuteReader();
        return linha.Read() ? new Pendente(Guid.Parse(linha.GetString(0)), linha.GetString(1)) : null;
    }

    public void Marcar(Guid id)
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "UPDATE saida SET publicado=1 WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Pedido ausente.");
    }
}
```

Siga os dois `INSERT` até `Commit`. Se o segundo falhar, descartar a [transação do SQLite](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/transactions) desfaz o primeiro. Os parâmetros separam dados de instruções SQL. `Proximo` escolhe uma pendência por ordem de `rowid` nesta tabela simples. Ler mantém o item pendente. `Marcar` será responsabilidade do publicador. Não seguraremos uma transação durante uma chamada de rede.

## Leia o que foi gravado

Os dois comandos voláteis da aula anterior já retornaram acima. A primeira condição nova recusa qualquer outra chamada iniciada por `volatil`. O padrão `..` aceita o restante da lista, inclusive quando está vazio. Rode `./m only PerdaTests` depois de salvar. Se retirar essa guarda, o comando desconhecido continuará devolvendo 2, mas o teste encontrará o arquivo criado. Restaure a guarda antes de seguir.

Para os comandos persistentes, a central prepara as tabelas, recebe o ID do chamador e mostra a primeira pendência. Os valores `com` e `sem` distinguem os contratos. A interface é de laboratório e pressupõe alguém autorizado a escolher o modo.

**Em `src/Central/Comandos.cs`, substitua**

```csharp
            return 0;
        }
        return 2;
    }
```

**Por**

```csharp
            return 0;
        }
        if (args is ["volatil", ..]) return 2;
        var arquivo = Environment.GetEnvironmentVariable("ArquivoAvisos")
            ?? Path.Combine(Path.GetTempPath(), "avisos.db");
        var banco = new Banco(arquivo).Preparar();
        if (args is ["novo", var id, "com" or "sem", var texto] && Guid.TryParse(id, out var codigo))
        {
            var novo = banco.Registrar(new Aviso(codigo, texto, args[2] == "com"));
            Console.WriteLine(novo ? "registrado" : "repetido");
            return 0;
        }
        if (args is ["pendente"])
        {
            Console.WriteLine(banco.Proximo()?.Id.ToString() ?? "vazio");
            return 0;
        }
        return 2;
    }
```

Cada teste abre um arquivo exclusivo. Desligar o pool de conexões facilita encerrar os acessos antes de excluir o arquivo. Um gatilho de teste simula uma falha exatamente na gravação da saída. Confira quantos pedidos ficaram depois dela.

**Arquivo `tests/Checks/Laboratorio.cs`**

```csharp
using Fluxo;

public sealed class Laboratorio : IDisposable
{
    public string Caminho { get; } = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
    public Banco Banco { get; }
    public Laboratorio() => Banco = new Banco(Caminho).Preparar();
    public Aviso Novo(bool chave = true) => new(Guid.NewGuid(), "Consulta às nove", chave);
    public void Dispose() => File.Delete(Caminho);
}
```

**Arquivo `tests/Checks/SaidaTests.cs`**

```csharp
using System.Text.Json;
using Fluxo;
using Microsoft.Data.Sqlite;
using Xunit;

public class SaidaTests
{
    [Fact]
    public void SobreviveAOutraConexao()
    {
        using var lab = new Laboratorio();
        var a = lab.Novo();
        Assert.True(lab.Banco.Registrar(a));
        var outro = new Banco(lab.Caminho).Preparar();
        var item = outro.Proximo()!;
        Assert.Equal(a.Id, item.Id);
        Assert.Equal(new Evento(1, a), JsonSerializer.Deserialize<Evento>(item.Corpo));
        outro.Marcar(a.Id);
        Assert.Null(lab.Banco.Proximo());
    }

    [Fact]
    public void NaoReabrePublicado()
    {
        using var lab = new Laboratorio();
        var a = lab.Novo();
        lab.Banco.Registrar(a);
        lab.Banco.Marcar(a.Id);
        Assert.False(lab.Banco.Registrar(a));
        Assert.Null(lab.Banco.Proximo());
        Assert.Throws<InvalidOperationException>(() => lab.Banco.Registrar(a with { Texto = "Outro" }));
    }

    [Fact]
    public void SaidaIgnoradaPermiteRetomarOMesmoPedido()
    {
        using var lab = new Laboratorio();
        var a = lab.Novo();
        using var db = lab.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TRIGGER ignorar BEFORE INSERT ON saida
            BEGIN SELECT RAISE(IGNORE); END;
            """;
        cmd.ExecuteNonQuery();
        var erro = Assert.Throws<InvalidOperationException>(() => lab.Banco.Registrar(a));
        Assert.Equal("Saída ausente.", erro.Message);
        cmd.CommandText = "SELECT count(*) FROM pedidos";
        Assert.Equal(0L, cmd.ExecuteScalar());
        Assert.Null(lab.Banco.Proximo());

        cmd.CommandText = "DROP TRIGGER ignorar";
        cmd.ExecuteNonQuery();
        Assert.True(lab.Banco.Registrar(a));
        Assert.False(lab.Banco.Registrar(a));
        Assert.Equal(a.Id, lab.Banco.Proximo()!.Id);
    }

    [Fact]
    public void FalhaNaSaidaDesfazPedido()
    {
        using var lab = new Laboratorio();
        using var db = lab.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TRIGGER parar BEFORE INSERT ON saida
            BEGIN SELECT RAISE(ABORT,'sem espaço'); END;
            """;
        cmd.ExecuteNonQuery();
        Assert.Throws<SqliteException>(() => lab.Banco.Registrar(lab.Novo()));
        cmd.CommandText = "SELECT count(*) FROM pedidos";
        Assert.Equal(0L, cmd.ExecuteScalar());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void RecusaTextoVazio(string texto)
    {
        using var lab = new Laboratorio();
        Assert.Throws<ArgumentException>(() => lab.Banco.Registrar(lab.Novo() with { Texto = texto }));
    }
}
```

## Sobreviva a uma troca de contêiner

O exercício começa sem pedidos gravados. Na primeira passagem, mantenha o volume das aulas anteriores. Ele guarda o ambiente de trabalho e a central ainda não registrou pedidos.

Se estiver repetindo a experiência com os mesmos IDs, rode `./m down` na bancada antiga. Escolha um nome de projeto livre, por exemplo `export COMPOSE_PROJECT_NAME=avisos-repeticao-02`, e repita esse mesmo comando nos outros terminais. Mantenha a porta escolhida no capítulo 1. O próximo `./m up` criará volumes próprios para esse nome e preservará os anteriores. Guarde o nome usado e mantenha a bancada para os exercícios seguintes. O ID abaixo reaparecerá na caixa de entrada.

```bash
# Máquina
./m up
./m only SaidaTests
./m test
id=10000000-0000-0000-0000-000000000001
./m central novo "$id" com "Consulta às nove"
./m down
./m up
./m central pendente
./m central novo "$id" com "Consulta às nove"
```

Espere 28 testes, `registrado`, o ID terminado em 1 e `repetido`. Se o pedido desapareceu, confira o nome do projeto Compose e o valor de `ArquivoAvisos` dentro de `./m shell`. Um banco em `/tmp` não acompanha a recriação do contêiner.

Na cópia de treino, troque a linha que lança “Saída ausente.” por `cmd.ExecuteNonQuery();` e rode `./m only SaidaTests`. Procure a falha de `Assert.Throws` em `SaidaIgnoradaPermiteRetomarOMesmoPedido`. O gatilho de `ABORT` continua produzindo a exceção esperada. Restaure a contagem e repita. Confira por que o teste reutiliza a mesma variável `a`. Se o pedido antigo tivesse sobrevivido sozinho, a primeira tentativa após retirar o gatilho seria considerada repetição. Com o recuo correto, ela cria a saída e só a seguinte é repetida. O ensaio termina na obrigação local. Nina ainda não tem um recibo do provedor.

**Desafio.** Remova `tx.Commit()`, rode `./m only SaidaTests` e restaure. Por que o gatilho que simula falta de espaço, sozinho, não basta?

**Resposta comentada.** Uma implementação que sempre desfaz gravações também deixaria zero pedidos na falha. O caminho de sucesso exige recuperar e marcar o item em outra conexão. Sem o commit, a marcação acusa “Pedido ausente”. Ainda falta provar que o próximo sistema recebeu a mensagem.

**A seguir** · [7. Duas confirmações para uma mensagem](07%20-%20Duas%20confirma%C3%A7%C3%B5es%20para%20uma%20mensagem.md)
