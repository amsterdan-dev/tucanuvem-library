# 9. A ficha e o recibo

Rui carimba a ordem como liberada e anota o número no caderno da equipe. A caneta acaba entre as duas tarefas. No fim do dia, a ficha diz que o trabalho pode começar, mas o número não está na lista de liberações.

Precisamos responder a duas perguntas diferentes. Como impedir que um atendente apague a decisão do outro? Como garantir que uma liberação confirmada tenha seu registro mesmo se algo falhar na segunda escrita?

## Abra um arquivo de verdade

Vamos usar SQLite com o provedor `Microsoft.Data.Sqlite`. Um arquivo temporário por exemplo permite fechar a conexão, voltar por outra e verificar o que ficou. O SQL explícito deixa visíveis as condições da escrita. O SDK e a biblioteca nativa chegam pelo ambiente Docker e pela restauração do pacote.

**Arquivo `src/Dados/Dados.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Aplicacao/Aplicacao.csproj" />
    <PackageReference Include="Microsoft.Data.Sqlite" Version="10.0.16" />
  </ItemGroup>
</Project>
```

**Em `Oficina.slnx`, substitua**

```xml
  <Project Path="src/Orcamentos/Orcamentos.csproj" />
  <Project Path="src/Aplicacao/Aplicacao.csproj" />
</Solution>
```

**Por**

```xml
  <Project Path="src/Orcamentos/Orcamentos.csproj" />
  <Project Path="src/Aplicacao/Aplicacao.csproj" />
  <Project Path="src/Dados/Dados.csproj" />
</Solution>
```

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <ProjectReference Include="../../src/Orcamentos/Orcamentos.csproj" />
    <ProjectReference Include="../../src/Aplicacao/Aplicacao.csproj" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <ProjectReference Include="../../src/Orcamentos/Orcamentos.csproj" />
    <ProjectReference Include="../../src/Aplicacao/Aplicacao.csproj" />
    <ProjectReference Include="../../src/Dados/Dados.csproj" />
  </ItemGroup>
</Project>
```

**Arquivo `src/Dados/Banco.cs`**

```csharp
using Microsoft.Data.Sqlite;

namespace Dados;

public sealed class Banco(string caminho)
{
    public SqliteConnection Abrir()
    {
        var opcoes = new SqliteConnectionStringBuilder
        {
            DataSource = caminho, Pooling = false, ForeignKeys = true
        };
        var conexao = new SqliteConnection(opcoes.ToString());
        conexao.Open();
        return conexao;
    }

    public void Preparar()
    {
        using var conexao = Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS casos (
                id TEXT PRIMARY KEY, versao INTEGER NOT NULL CHECK(versao > 0),
                servico TEXT NOT NULL, centavos INTEGER NOT NULL,
                aceita INTEGER NOT NULL, coberta INTEGER NOT NULL,
                controle INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS liberacoes (
                ordem TEXT PRIMARY KEY REFERENCES casos(id),
                versao INTEGER NOT NULL CHECK(versao > 0)
            );
            """;
        cmd.ExecuteNonQuery();
    }
}
```

`casos` conserva a última fotografia e seu controle. `liberacoes` conserva o número e a versão efetivamente liberada. A chave primária pela ordem expressa a escolha de encerrar o piloto na primeira liberação. Uma chave pela dupla permitiria liberar a mesma ordem duas vezes em versões diferentes.

Ativamos chaves estrangeiras por conexão. Desligamos o reaproveitamento de conexões para dar ao arquivo de teste uma vida previsível. `CREATE TABLE IF NOT EXISTS` inicializa a bancada vazia. Alterar a definição de uma tabela existente exigiria uma migração.

## Faça a comparação onde a escrita acontece

**Arquivo `src/Dados/Arquivo.cs`**

```csharp
using Aplicacao;
using Execucao;
using Microsoft.Data.Sqlite;

namespace Dados;

public sealed class Arquivo(Banco banco) : IAtendimentos
{
    private static void Vincular(SqliteCommand cmd, Estado foto)
    {
        cmd.Parameters.AddWithValue("$id", foto.Id.ToString());
        cmd.Parameters.AddWithValue("$v", foto.Versao);
        cmd.Parameters.AddWithValue("$s", foto.Servico);
        cmd.Parameters.AddWithValue("$c", foto.Centavos);
        cmd.Parameters.AddWithValue("$a", foto.Aceita);
        cmd.Parameters.AddWithValue("$g", foto.Coberta);
    }

    public void Incluir(Estado inicial)
    {
        Leitura.ConferirAbertura(inicial);
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            INSERT INTO casos(id, versao, servico, centavos, aceita, coberta, controle)
            VALUES ($id, $v, $s, $c, $a, $g, 0)
            """;
        Vincular(cmd, inicial);
        cmd.ExecuteNonQuery();
    }

    public Leitura Obter(Guid id)
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT versao, servico, centavos, aceita, coberta, controle
            FROM casos WHERE id = $id
            """;
        cmd.Parameters.AddWithValue("$id", id.ToString());
        using var row = cmd.ExecuteReader();
        if (!row.Read()) throw new KeyNotFoundException();
        var foto = new Estado(id, row.GetInt32(0), row.GetString(1),
            row.GetInt32(2), row.GetBoolean(3), row.GetBoolean(4));
        return new Leitura(foto, row.GetInt64(5));
    }

    public void Salvar(Leitura anterior, Estado atual, ReparoLiberado? fato)
    {
        anterior.ConferirMudanca(atual, fato);
        using var db = banco.Abrir();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            UPDATE casos SET versao=$v, servico=$s, centavos=$c, aceita=$a, coberta=$g,
                controle=controle+1
            WHERE id=$id AND controle=$anterior
              AND versao=$versao AND servico=$servico AND centavos=$centavos
              AND aceita=$aceita AND coberta=$coberta
            """;
        Vincular(cmd, atual);
        cmd.Parameters.AddWithValue("$anterior", anterior.Controle);
        cmd.Parameters.AddWithValue("$versao", anterior.Foto.Versao);
        cmd.Parameters.AddWithValue("$servico", anterior.Foto.Servico);
        cmd.Parameters.AddWithValue("$centavos", anterior.Foto.Centavos);
        cmd.Parameters.AddWithValue("$aceita", anterior.Foto.Aceita);
        cmd.Parameters.AddWithValue("$coberta", anterior.Foto.Coberta);
        if (cmd.ExecuteNonQuery() != 1) throw new ConflitoDeGravacao();

        if (fato is not null)
        {
            using var inserir = db.CreateCommand();
            inserir.Transaction = tx;
            inserir.CommandText = "INSERT INTO liberacoes(ordem, versao) VALUES ($id, $v)";
            inserir.Parameters.AddWithValue("$id", fato.OrdemId.ToString());
            inserir.Parameters.AddWithValue("$v", fato.Versao);
            inserir.ExecuteNonQuery();
        }
        tx.Commit();
    }
}
```

Leia a última parte primeiro. Para concluir a [transação local](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/transactions), as escritas necessárias precisam passar pela mesma conexão e receber a mesma transação. `Commit` encerra o trabalho. Se sairmos por exceção antes disso, o descarte da transação pendente desfaz as mudanças.

Na primeira escrita, o `WHERE` compara o identificador, o controle e os campos da ficha anterior. Imagine uma cópia que mantém o controle certo e apaga o aceite com `with`. Conferir só o número deixaria a cópia passar. O teste `ControleCertoNaoSubstituiAFotoLida` exercita essa diferença. A atualização incrementa o controle na mesma instrução. Zero linhas dispara conflito. A inserção do fato vem depois dessa verificação.

Os [parâmetros](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/parameters) separam o texto do serviço da instrução SQL. A descrição pode conter apóstrofo. Usamos chamadas síncronas porque o [provedor do SQLite executa os métodos assíncronos de forma síncrona](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/async). Isso ocupa a thread durante a operação. Meça o impacto antes de levar a escolha a uma API movimentada.

## Consulte por outro balcão

**Arquivo `tests/Checks/Laboratorio.cs`**

```csharp
using Aplicacao;
using Dados;

public sealed class Laboratorio : IDisposable
{
    private readonly string caminho = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
    public Banco Banco { get; }

    public Laboratorio()
    {
        Banco = new Banco(caminho);
        Banco.Preparar();
    }

    public Recepcao Balcao() => new(new Arquivo(Banco));

    public int[] VersoesLiberadas(Guid id)
    {
        using var db = Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT versao FROM liberacoes WHERE ordem=$id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        using var linhas = cmd.ExecuteReader();
        var lista = new List<int>();
        while (linhas.Read()) lista.Add(linhas.GetInt32(0));
        return lista.ToArray();
    }

    public void Dispose() => File.Delete(caminho);
}
```

**Arquivo `tests/Checks/ArquivoTests.cs`**

```csharp
using Aplicacao;
using Dados;
using Execucao;
using Orcamentos;
using Xunit;

public class ArquivoTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OutroBalcaoVeUmaLiberacao(bool aceitePrimeiro)
    {
        using var lab = new Laboratorio();
        var id = lab.Balcao().Abrir(new Escopo("Caixa d'água", 25000)).Id;
        var garantia = new Parecer(id.ToString(), 1, "AUT");
        if (aceitePrimeiro) lab.Balcao().Aceitar(id, 1);
        lab.Balcao().Receber(id, garantia);
        var ontem = new Arquivo(lab.Banco).Obter(id);
        Assert.Equal(aceitePrimeiro, ontem.Foto.Liberada);
        Assert.Equal(aceitePrimeiro ? 2L : 1L, ontem.Controle);
        Assert.Equal(aceitePrimeiro, lab.VersoesLiberadas(id).Any());

        var hoje = lab.Balcao().Consultar(id);
        Assert.Equal(ontem.Foto, hoje);
        Assert.Equal(ontem, new Arquivo(lab.Banco).Obter(id));
        lab.Balcao().Aceitar(id, 1);
        lab.Balcao().Receber(id, garantia);

        var salvo = new Arquivo(lab.Banco).Obter(id);
        Assert.True(salvo.Foto.Liberada);
        Assert.Equal("Caixa d'água", salvo.Foto.Servico);
        Assert.Equal(2L, salvo.Controle);
        Assert.Equal(1, Assert.Single(lab.VersoesLiberadas(id)));
    }

    [Fact]
    public void AntigaNaoAutorizaANova()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Receber(id, new Parecer(id.ToString(), 1, "AUT"));
        balcao.Revisar(id, 1, new Escopo("Tensor", 18000));
        balcao.Aceitar(id, 2);
        Assert.Throws<ReferenciaIncompativel>(() =>
            balcao.Receber(id, new Parecer(id.ToString(), 1, "AUT")));
        Assert.Empty(lab.VersoesLiberadas(id));
        balcao.Receber(id, new Parecer(id.ToString(), 2, "AUT"));
        Assert.Equal(2, Assert.Single(lab.VersoesLiberadas(id)));
    }

    [Fact]
    public void SoOPrecoMudou()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Tensor", 18000)).Id;
        balcao.Aceitar(id, 1);
        balcao.Revisar(id, 1, new Escopo("Tensor", 18500));
        var ficha = lab.Balcao().Consultar(id);
        Assert.Equal(id, ficha.Id);
        Assert.Equal("Tensor", ficha.Servico);
        Assert.Equal(18500, ficha.Centavos);
        Assert.Equal(2, ficha.Versao);
        Assert.False(ficha.Aceita);
        Assert.False(ficha.Liberada);
        Assert.Empty(lab.VersoesLiberadas(id));
    }

    [Fact]
    public void AberturaNaoImportaDecisoes()
    {
        using var lab = new Laboratorio();
        var repo = new Arquivo(lab.Banco);
        var inicial = new Estado(Guid.NewGuid(), 1, "Correia", 18000, false, false);
        Assert.Throws<ArgumentException>(() => repo.Incluir(inicial with { Aceita = true, Coberta = true }));
        Assert.Throws<ArgumentException>(() => repo.Incluir(inicial with { Versao = 2 }));
        Assert.Throws<KeyNotFoundException>(() => repo.Obter(inicial.Id));
        repo.Incluir(inicial);
        Assert.Equal(new Leitura(inicial, 0), repo.Obter(inicial.Id));
    }

    [Fact]
    public void ReciboPreservaALiberacao()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Aceitar(id, 1);
        var garantia = new Parecer(id.ToString(), 1, "AUT");
        balcao.Receber(id, garantia);
        var repo = new Arquivo(lab.Banco);
        var antes = repo.Obter(id);
        Assert.Throws<ArgumentException>(() =>
            repo.Salvar(antes, antes.Foto with { Coberta = false }, null));
        Assert.Equal(antes.Foto, balcao.Receber(id, garantia));
        Assert.Equal(antes, repo.Obter(id));
        Assert.Equal(1, Assert.Single(lab.VersoesLiberadas(id)));
    }

    [Fact]
    public void ControleCertoNaoSubstituiAFotoLida()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Aceitar(id, 1);
        var repo = new Arquivo(lab.Banco);
        var antes = repo.Obter(id);
        var outra = antes with { Foto = antes.Foto with { Aceita = false } };
        Assert.Throws<ConflitoDeGravacao>(() =>
            repo.Salvar(outra, outra.Foto with { Coberta = true }, null));
        Assert.Equal(antes, repo.Obter(id));
        Assert.Empty(lab.VersoesLiberadas(id));
    }

    [Fact]
    public void ConsultaInexistenteNaoCriaAtendimento()
    {
        using var lab = new Laboratorio();
        Assert.Throws<KeyNotFoundException>(() => lab.Balcao().Consultar(Guid.NewGuid()));
    }
}
```

```bash
# Máquina
./m only ArquivoTests
./m test
```

Confira oito casos novos e 52 no conjunto. Nos dois primeiros orçamentos que comparamos, o nome do serviço mudava e o valor ficava igual. Agora conserve o tensor e aumente o preço em R$ 5,00. Bia pode usar o aceite de R$ 180,00 para cobrar R$ 185,00? Abra outra recepção e leia a ficha antes de responder. O preço novo precisa ter chegado ao banco e o aceite anterior precisa ter ficado para trás. Na história da caixa d'água, a leitura usa outro repositório. O teste procura a descrição, o controle e a linha efetivamente inserida. Na troca para tensor ele também olha o caderno **antes** da confirmação correta.

Refaça a experiência do capítulo 7 olhando o arquivo. Leia o caso `aceitePrimeiro = false`. Quando Bia encerra o turno, só a garantia respondeu. Temos controle 1 e nenhum recibo. A consulta de amanhã tem de deixar isso intacto. Quando o cliente aceita, chegamos a 2 e a um recibo. Inverta o parâmetro. Qual dessas duas marcas já existia ontem? Ambas. A conferência final é idêntica nos dois caminhos. É a medição no meio que os distingue. Aqui trocamos os objetos de acesso ao mesmo arquivo dentro de um processo. Um corte de energia exigiria outro ensaio.

## Exercício · Uma caneta sem tinta

Comente apenas `inserir.ExecuteNonQuery()`. A operação termina sem erro. Qual verificação percebe a perda?

**Resposta comentada.** Procure quatro falhas nos oito casos de `ArquivoTests`. Com aceite prévio, a comparação entre a existência do recibo e a liberação já denuncia a divergência. Sem o aceite prévio e no caso da troca para o tensor, `Assert.Single` encontra zero recibos no fim do reparo. O caso `ReciboPreservaALiberacao` também exige o recibo após a tentativa recusada de reabrir a ordem. A transação garantiu que todas as instruções executadas fossem confirmadas juntas. Faltou executar uma delas. Desfaça a mudança. Agora vamos provocar uma falha durante a inserção.

**A seguir** · [10. O último telefonema chega duas vezes](10%20-%20O%20%C3%BAltimo%20telefonema%20chega%20duas%20vezes.md)
