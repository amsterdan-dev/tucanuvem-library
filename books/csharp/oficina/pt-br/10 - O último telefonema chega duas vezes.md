# 10. O último telefonema chega duas vezes

Rui e Bia estão com a mesma ordem aberta. O cliente já aceitou. O parceiro reenvia a autorização e os dois atendentes tentam registrar a confirmação. Cada cópia local produz um `ReparoLiberado` perfeitamente plausível.

Cubra a última linha do desenho. Tente encontrar uma maneira de chegar a duas gravações partindo do controle 1.

```text
Rui  lê 1 ── calcula a liberação ─────────── tenta escrever com 1
Bia  lê 1 ── calcula a liberação ── escreve com 1 → controle 2
Rui  encontra zero linhas elegíveis → precisa ler de novo
```

A memória pode produzir duas intenções. O que conta para a oficina é o recibo confirmado. Enviar um e-mail ao calcular o fato ainda poderia produzir dois e-mails. O programa não realiza esse envio.

## Reforce o contrato do repositório

Existe uma maneira mais simples de perder o caderno. Um chamador pode enviar a fotografia liberada sem o evento, ou enviar um evento da edição errada. Vamos comparar o que veio com a transição que a fotografia descreve.

**Em `src/Dados/Arquivo.cs`, substitua**

```csharp
    {
        if (anterior.Foto.Id != atual.Id) throw new ArgumentException(nameof(atual));
        using var db = banco.Abrir();
        using var tx = db.BeginTransaction();
```

**Por**

```csharp
    {
        if (anterior.Foto.Id != atual.Id) throw new ArgumentException(nameof(atual));
        var esperado = !anterior.Foto.Liberada && atual.Liberada
            ? new ReparoLiberado(atual.Id, atual.Versao)
            : null;
        if (esperado != fato) throw new ArgumentException(nameof(fato));
        using var db = banco.Abrir();
        using var tx = db.BeginTransaction();
```

O repositório confere a coerência entre os argumentos. A política continua em Execução. A conferência pressupõe que a leitura anterior veio do próprio repositório e que o estado novo veio do atendimento. Clientes externos não recebem acesso a `Salvar`.

## Três experiências com resultados observáveis

1. Dê a duas tarefas a mesma leitura. Ao esperar ambas, exija uma gravação e um conflito. Reenvie a confirmação pelo balcão, que consulta a versão atual.
2. Faça uma revisão ganhar a corrida contra um aceite antigo seguido de autorização. Quem perdeu precisa descobrir que o serviço mudou.
3. Interrompa o banco **depois** da escrita da ficha e **antes** de inserir o recibo. Abra outra conexão e leia tudo de novo.

**Arquivo `tests/Checks/ConcorrenciaTests.cs`**

```csharp
using Aplicacao;
using Dados;
using Execucao;
using Microsoft.Data.Sqlite;
using Orcamentos;
using Xunit;

public class ConcorrenciaTests
{
    [Fact]
    public async Task DuasConfirmacoesFinaisUmaUnicaGravacao()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Aceitar(id, 1);
        var msg = new Parecer(id.ToString(), 1, "AUT");
        var leitura = new Arquivo(lab.Banco).Obter(id);

        bool Tentar()
        {
            var caso = Atendimento.Retomar(leitura.Foto);
            var fato = caso.Receber(msg);
            try
            {
                new Arquivo(lab.Banco).Salvar(leitura, caso.Fotografar(), fato);
                return true;
            }
            catch (ConflitoDeGravacao) { return false; }
        }

        var ct = TestContext.Current.CancellationToken;
        var respostas = await Task.WhenAll(Task.Run(Tentar, ct), Task.Run(Tentar, ct));
        Assert.NotEqual(respostas[0], respostas[1]);
        Assert.True(balcao.Receber(id, msg).Liberada);
        Assert.Equal(1, Assert.Single(lab.VersoesLiberadas(id)));
    }

    [Fact]
    public void FichaAntigaNaoRessuscitaAceite()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Aceitar(id, 1);
        var repo = new Arquivo(lab.Banco);
        var antiga = repo.Obter(id);
        var copia = Atendimento.Retomar(antiga.Foto);
        var fato = copia.Receber(new Parecer(id.ToString(), 1, "AUT"));

        balcao.Revisar(id, 1, new Escopo("Tensor", 18500));
        Assert.Throws<ConflitoDeGravacao>(() => repo.Salvar(antiga, copia.Fotografar(), fato));
        Assert.Equal(2, balcao.Consultar(id).Versao);
        Assert.Empty(lab.VersoesLiberadas(id));
    }

    [Fact]
    public void FalhaAoGravarFatoDesfazMudanca()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Aceitar(id, 1);
        using var db = lab.Banco.Abrir();
        using var comando = db.CreateCommand();
        comando.CommandText = """
            CREATE TRIGGER interromper BEFORE INSERT ON liberacoes
            BEGIN SELECT RAISE(ABORT, 'falha de ensaio'); END;
            """;
        comando.ExecuteNonQuery();
        var msg = new Parecer(id.ToString(), 1, "AUT");
        var erro = Assert.Throws<SqliteException>(() => balcao.Receber(id, msg));
        Assert.Contains("falha de ensaio", erro.Message);
        var salvo = new Arquivo(lab.Banco).Obter(id);
        Assert.True(salvo.Foto.Aceita);
        Assert.False(salvo.Foto.Coberta);
        Assert.Equal(1L, salvo.Controle);
        Assert.Empty(lab.VersoesLiberadas(id));

        comando.CommandText = "DROP TRIGGER interromper";
        comando.ExecuteNonQuery();
        Assert.True(balcao.Receber(id, msg).Liberada);
        Assert.Single(lab.VersoesLiberadas(id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RecusaFatoAusenteOuTrocado(bool ausente)
    {
        using var lab = new Laboratorio();
        var id = lab.Balcao().Abrir(new Escopo("Correia", 18000)).Id;
        var repo = new Arquivo(lab.Banco);
        var antes = repo.Obter(id);
        var atual = antes.Foto with { Aceita = true, Coberta = true };
        var fato = ausente ? null : new ReparoLiberado(id, 2);
        Assert.Throws<ArgumentException>(() => repo.Salvar(antes, atual, fato));
        Assert.Equal(antes, repo.Obter(id));
    }
}
```

```bash
# Máquina
./m only ConcorrenciaTests
./m test
```

Espere cinco casos novos, incluindo as duas variantes do contrato, e 53 no total. O primeiro teste compartilha a leitura de propósito. Mesmo se o escalonador executar as tarefas em sequência, as duas tentam usar o controle antigo. Ele verifica o resultado dessa disputa específica. Para medir contenção, tempos de espera e falhas sob carga seriam necessários outros experimentos.

No teste da caneta usamos um [gatilho temporário do ensaio](https://www.sqlite.org/lang_createtrigger.html) no arquivo descartável. `RAISE(ABORT, ...)` interrompe a instrução de inserção. É a saída da transação sem `Commit` que desfaz também a atualização anterior. A nova leitura precisa mostrar aceite, nenhuma cobertura, controle 1 e zero recibos. Remover o gatilho e tentar novamente confirma a recuperação.

## Exercício · Tentar outra vez com qual versão

Remova a linha que compara `esperado` com `fato`, rode a classe e restaure a linha. Depois explique por que o balcão não deve trocar automaticamente 1 por 2 ao receber um conflito.

**Resposta comentada.** As duas variantes de `RecusaFatoAusenteOuTrocado` deixam de encontrar a exceção esperada. Num conflito real, primeiro releia. Se a mesma confirmação já entrou, repetir o pedido original pode ser inofensivo. Se o serviço mudou, reescrever a versão aplicaria ao tensor uma autorização dada para a correia.

**A seguir** · [11. A fila pode esperar](11%20-%20A%20fila%20pode%20esperar.md)
