# 8. Quem carimbou a ficha

— A despesa de Lia entrou pelo arquivo ou pelo celular?

A pergunta parece fácil até Paulo se lembrar das tentativas repetidas. Se escrevermos o canal em toda chamada, veremos apenas a tentativa mais recente. Ele quer descobrir qual delas registrou o pagamento.

## Especifique o que será auditado

O registro contém o código, o operador, o canal vencedor e o instante informado pelo banco. Só existe quando o pagamento foi confirmado. O modelo não registra tentativas de acesso negadas nem oferece uma trilha inviolável. Uma auditoria de segurança teria requisitos adicionais.

O chamador conhece o canal de entrada. `Despesa` continua tratando os dois caminhos da mesma forma. Por isso vamos passar a origem pelo caso de uso até a porta de escrita. Chamadas diretas de laboratório ficam com o nome `Interno`.

**Em `src/Aplicacao/Solicitacoes/Solicitar.cs`, substitua**

```csharp
namespace Aplicacao.Solicitacoes;

public interface IRegistro
{
    Despesa? Obter(int codigo);
    bool TentarGravar(Lancamento item);
}

```

**Por**

```csharp
namespace Aplicacao.Solicitacoes;

public enum Canal { Interno, Http, Arquivo }

public interface IRegistro
{
    Despesa? Obter(int codigo);
    bool TentarGravar(Lancamento item, string operador, Canal canal);
}

```

**Em `src/Aplicacao/Solicitacoes/Solicitar.cs`, substitua**

```csharp
public sealed class Solicitar(IRegistro registro)
{
    public Resposta Executar(int codigo, string operador)
    {
        var despesa = registro.Obter(codigo);
```

**Por**

```csharp
public sealed class Solicitar(IRegistro registro)
{
    public Resposta Executar(int codigo, string operador, Canal canal = Canal.Interno)
    {
        var despesa = registro.Obter(codigo);
```

**Em `src/Aplicacao/Solicitacoes/Solicitar.cs`, substitua**

```csharp

        var item = despesa.Reembolsar();
        if (item is null || !registro.TentarGravar(item))
            return new(Situacao.Repetido);
        return new(Situacao.Registrado, item);
```

**Por**

```csharp

        var item = despesa.Reembolsar();
        if (item is null || !registro.TentarGravar(item, operador, canal))
            return new(Situacao.Repetido);
        return new(Situacao.Registrado, item);
```

Ajuste a assinatura nas implementações auxiliares de memória e de disputa. A memória cobre o comportamento básico de unicidade. A prova da auditoria vai usar o banco.

**Em `src/Infra/Memoria.cs`, substitua**

```csharp
    };

    public bool TentarGravar(Lancamento item) => pagos.TryAdd(item.Codigo, item);
}
```

**Por**

```csharp
    };

    public bool TentarGravar(Lancamento item, string operador, Canal canal) => pagos.TryAdd(item.Codigo, item);
}
```

**Em `tests/Checks/SolicitarTests.cs`, substitua**

```csharp
    {
        public Despesa? Obter(int codigo) => new(codigo, "lia", 4280);
        public bool TentarGravar(Lancamento item) => false;
    }

```

**Por**

```csharp
    {
        public Despesa? Obter(int codigo) => new(codigo, "lia", 4280);
        public bool TentarGravar(Lancamento item, string operador, Canal canal) => false;
    }

```

O canal é escolhido pelo código de entrada. Nem o arquivo nem o corpo da requisição podem declará-lo.

**Em `src/Api/Program.cs`, substitua**

```csharp
    var pessoa = req.Headers["X-Operador"].ToString();
    if (pessoa is not ("lia" or "rui")) return Results.Unauthorized();
    var resposta = caso.Executar(codigo, pessoa);
    return resposta.Situacao switch
    {
```

**Por**

```csharp
    var pessoa = req.Headers["X-Operador"].ToString();
    if (pessoa is not ("lia" or "rui")) return Results.Unauthorized();
    var resposta = caso.Executar(codigo, pessoa, Canal.Http);
    return resposta.Situacao switch
    {
```

**Em `src/Importacao/Importar.cs`, substitua**

```csharp
            var codigo = Ler(texto);
            var resultado = codigo is int id
                ? solicitar.Executar(id, operador).Situacao
                : (Situacao?)null;
            yield return new Retorno(numero, codigo, resultado);
```

**Por**

```csharp
            var codigo = Ler(texto);
            var resultado = codigo is int id
                ? solicitar.Executar(id, operador, Canal.Arquivo).Situacao
                : (Situacao?)null;
            yield return new Retorno(numero, codigo, resultado);
```

## Escolha o limite da transação

Há três instantes que vale desenhar.

```text
início → inserir pagamento → inserir auditoria → confirmar
                  │                  │
            chave ocupada       falha de escrita
                  ↓                  ↓
             sem mudança       desfazer pagamento
```

Uma falha depois da confirmação já encontra as duas linhas persistidas. Reenviar a mesma despesa não pode alterar o canal original. Esse é o limite de consistência que justifica colocar as instruções na mesma [transação SQLite](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/transactions).

**Em `src/Infra/Banco.cs`, substitua**

```csharp
                centavos INTEGER NOT NULL CHECK(centavos > 0)
            );
            INSERT INTO despesas VALUES (41,'lia',4280),(42,'rui',15500),(43,'lia',870)
            ON CONFLICT(codigo) DO NOTHING;
```

**Por**

```csharp
                centavos INTEGER NOT NULL CHECK(centavos > 0)
            );
            CREATE TABLE IF NOT EXISTS auditoria (
                codigo INTEGER PRIMARY KEY REFERENCES pagamentos(codigo),
                operador TEXT NOT NULL, canal TEXT NOT NULL,
                instante TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            INSERT INTO despesas VALUES (41,'lia',4280),(42,'rui',15500),(43,'lia',870)
            ON CONFLICT(codigo) DO NOTHING;
```

**Em `src/Infra/Registro.cs`, substitua**

```csharp
    }

    public bool TentarGravar(Lancamento item)
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            INSERT INTO pagamentos(codigo, centavos) VALUES ($id, $valor)
```

**Por**

```csharp
    }

    public bool TentarGravar(Lancamento item, string operador, Canal canal)
    {
        using var db = banco.Abrir();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO pagamentos(codigo, centavos) VALUES ($id, $valor)
```

**Em `src/Infra/Registro.cs`, substitua**

```csharp
        cmd.Parameters.AddWithValue("$id", item.Codigo);
        cmd.Parameters.AddWithValue("$valor", item.Centavos);
        return cmd.ExecuteNonQuery() == 1;
    }
}
```

**Por**

```csharp
        cmd.Parameters.AddWithValue("$id", item.Codigo);
        cmd.Parameters.AddWithValue("$valor", item.Centavos);
        if (cmd.ExecuteNonQuery() == 0) return false;

        using var trilha = db.CreateCommand();
        trilha.Transaction = tx;
        trilha.CommandText = """
            INSERT INTO auditoria(codigo, operador, canal)
            VALUES ($id, $pessoa, $canal)
            """;
        trilha.Parameters.AddWithValue("$id", item.Codigo);
        trilha.Parameters.AddWithValue("$pessoa", operador);
        trilha.Parameters.AddWithValue("$canal", canal.ToString());
        trilha.ExecuteNonQuery();
        tx.Commit();
        return true;
    }
}
```

O retorno antecipado por chave ocupada encerra a tentativa sem escrever a trilha. Se a gravação do carimbo falhar, a transação será descartada sem `Commit`. As duas instruções usam a mesma conexão e a mesma transação. A preparação adiciona uma tabela. O que fazer com despesas anteriores ao capítulo 8? Vamos preservar o pagamento e admitir que desconhecemos a origem.

## Quebre a segunda escrita

**Em `tests/Checks/CanaisTests.cs`, substitua**

```csharp
using System.Net;
using Infra;
```

**Por**

```csharp
using Aplicacao.Solicitacoes;
using System.Net;
using Infra;
```

**Em `tests/Checks/CanaisTests.cs`, substitua**

```csharp
            cmd.CommandText = "SELECT SUM(centavos) FROM pagamentos";
            Assert.Equal(4280L, cmd.ExecuteScalar());
        }
        finally { File.Delete(caminho); }
```

**Por**

```csharp
            cmd.CommandText = "SELECT SUM(centavos) FROM pagamentos";
            Assert.Equal(4280L, cmd.ExecuteScalar());
            cmd.CommandText = "SELECT canal FROM auditoria WHERE codigo = 41";
            Assert.Equal(lotePrimeiro ? "Arquivo" : "Http", cmd.ExecuteScalar());
        }
        finally { File.Delete(caminho); }
```

**Em `tests/Checks/CanaisTests.cs`, substitua**

```csharp
        var x = a.Obter(43)!.Reembolsar()!;
        var y = b.Obter(43)!.Reembolsar()!;
        Assert.True(a.TentarGravar(x));
        Assert.False(b.TentarGravar(y));
        Assert.True(new Registro(host.Banco).Obter(43)!.Reembolsada);
    }
```

**Por**

```csharp
        var x = a.Obter(43)!.Reembolsar()!;
        var y = b.Obter(43)!.Reembolsar()!;
        Assert.True(a.TentarGravar(x, "lia", Canal.Interno));
        Assert.False(b.TentarGravar(y, "lia", Canal.Interno));
        Assert.True(new Registro(host.Banco).Obter(43)!.Reembolsada);
    }
```

**Arquivo `tests/Checks/AuditoriaTests.cs`**

```csharp
using Aplicacao.Solicitacoes;
using Infra;
using Microsoft.Data.Sqlite;
using Xunit;

public class AuditoriaTests
{
    [Fact]
    public void FalhaNoCarimboDesfazPagamento()
    {
        using var host = new Cenario();
        using var db = host.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TRIGGER parar BEFORE INSERT ON auditoria
            BEGIN SELECT RAISE(ABORT, 'sem carimbo'); END;
            """;
        cmd.ExecuteNonQuery();

        var registro = new Registro(host.Banco);
        var caso = new Solicitar(registro);
        var erro = Assert.Throws<SqliteException>(() => caso.Executar(41, "lia"));
        Assert.Contains("sem carimbo", erro.Message);
        Assert.False(registro.Obter(41)!.Reembolsada);

        cmd.CommandText = "DROP TRIGGER parar";
        cmd.ExecuteNonQuery();
        Assert.Equal(Situacao.Registrado, caso.Executar(41, "lia").Situacao);
        cmd.CommandText = "SELECT operador FROM auditoria";
        Assert.Equal("lia", cmd.ExecuteScalar());
    }

    [Fact]
    public void NegativaNaoViraPagamento()
    {
        using var host = new Cenario();
        var caso = new Solicitar(new Registro(host.Banco));
        Assert.Equal(Situacao.Proibido, caso.Executar(42, "lia").Situacao);
        using var db = host.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM auditoria";
        Assert.Equal(0L, cmd.ExecuteScalar());
    }

    [Fact]
    public void TitularDiferente()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        var caso = new Solicitar(new Registro(banco));
        Assert.Equal(Situacao.Registrado, caso.Executar(42, "rui", Canal.Arquivo).Situacao);
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT operador||':'||canal||':'||instante FROM auditoria WHERE codigo=42";
        var antes = Assert.IsType<string>(cmd.ExecuteScalar());
        Assert.StartsWith("rui:Arquivo:", antes);
        Assert.Equal(Situacao.Repetido, caso.Executar(42, "rui", Canal.Http).Situacao);
        Assert.Equal(antes, cmd.ExecuteScalar());
    }
}
```

```bash
# Máquina
./m only AuditoriaTests
./m only CanaisTests
./m test
```

Os três casos de auditoria elevam o conjunto a 43. O [gatilho SQLite](https://www.sqlite.org/lang_createtrigger.html) é criado apenas no banco temporário. `RAISE(ABORT, ...)` interrompe a inserção do carimbo. Sair da transação sem confirmar desfaz a escrita anterior. Uma leitura por outra conexão verifica a despesa aberta. Retirar o gatilho permite concluir a mesma operação.

## O carimbo que falta e o carimbo de outra pessoa

![O pagamento e o carimbo ficam pendentes até a confirmação. Se o carimbo falhar, a transação é desfeita.](imagens/transacao.png)

A 41 paga no capítulo 7 antecede a criação da tabela. Criar a tabela hoje não recupera quem fez o pedido ontem. No teste `TitularDiferente` use uma despesa nova, a 42. Ela chega pelo arquivo de Rui e volta pelo celular dele. Anote qual operador, canal e instante devem permanecer.

**Conferência.** Compare o carimbo inteiro antes e depois. Deve continuar com `rui`, `Arquivo` e a hora da primeira gravação. Conferir só despesas de Lia deixaria passar um programa que escreve `lia` em todas as fichas. Dois instantes podem coincidir no mesmo segundo. A mudança de canal torna a substituição visível até nesse caso.

O ensaio de falha usa um banco que avisa quando a instrução falha. Um gatilho que silenciosamente ignore a inserção deixaria um pagamento sem carimbo neste código. Se o esquema admitir isso, confira também se a segunda instrução afetou uma linha antes de confirmar e defina como os dois programas comunicarão a falha.

## Exercício · Um carimbo que nunca falha

Comente somente `trilha.ExecuteNonQuery()`. Qual dos testes percebe a falha se o banco não acusar erro?

**Resposta comentada.** O gatilho nunca é chamado, então o teste deixa de encontrar a exceção esperada. O teste dos canais também perde a origem vencedora. Uma transação torna atômicas as instruções executadas. Ela não descobre uma instrução esquecida. Restaure a linha antes de avançar.

**A seguir** · [9. O lote parou na segunda linha](09%20-%20O%20lote%20parou%20na%20segunda%20linha.md)
