# 9. O lote parou na segunda linha

Paulo chega com três papéis. Na frente há a despesa 43, atrás a 41 e por último o número 999. O banco recusa o carimbo da 41. Ele precisa reenviar os três? Pode prometer a Lia que nada aconteceu?

Cubra as respostas abaixo e escreva o estado que espera encontrar em outra conexão. A resposta depende de uma escolha do capítulo anterior. Onde começa e termina a transação?

## Duas escalas de falha

Cada linha confirmada encerra uma transação. O arquivo inteiro atravessa várias. A 43 sobrevive. A 41 volta a ficar aberta. A linha 999 nem chega ao caso de uso. Uma importação que exigisse “tudo ou nada” precisaria de outro contrato e outro limite de transação.

| Incidente | Continuação | Sinal para quem opera |
| --- | --- | --- |
| Linha fora do formato | Ler a próxima | Invalida, saída final 3 |
| Despesa já paga | Ler a próxima | Repetido, saída final 3 |
| Falha de acesso ao arquivo | Interromper | Saída 4 |
| Falha SQLite | Interromper | Saída 5 |

Um erro técnico pode interromper o processo depois de avisos de negócio. O código final representa a interrupção. As linhas anteriores continuam no relatório. Confira o que ficou registrado antes de retomar.

## Traduza a falha onde existe um destinatário

**Em `src/Lote/Entrada.cs`, substitua**

```csharp
            return falhou ? 3 : 0;
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
```

**Por**

```csharp
            return falhou ? 3 : 0;
        }
        catch (Microsoft.Data.Sqlite.SqliteException)
        {
            saida.WriteLine("Falha de armazenamento. Confira as linhas já processadas.");
            return 5;
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
```

O executável já conhece a implementação que escolheu. Capturar a exceção específica aqui é uma dependência deliberada do programa externo. Se precisarmos trocar o banco e distribuir essa tradução por muitos consumidores, podemos definir uma falha de armazenamento estável e traduzi-la no adaptador. Hoje a aplicação permanece livre do tipo do provedor.

**Em `src/Api/Program.cs`, substitua**

```csharp
var app = builder.Build();
app.Services.GetRequiredService<Banco>();

app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo, HttpRequest req, Solicitar caso) =>
```

**Por**

```csharp
var app = builder.Build();
app.Services.GetRequiredService<Banco>();

app.UseExceptionHandler(falha => falha.Run(contexto =>
    Results.Problem(statusCode: 500, title: "Falha ao processar a operação.")
        .ExecuteAsync(contexto)));

app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo, HttpRequest req, Solicitar caso) =>
```

A API instala um [tratador de exceções](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-10.0) para as requisições. Um problema inesperado vira uma resposta 500 com um título controlado. A inicialização do banco acontece antes de servir tráfego e ainda pode impedir a partida. Um 409 continua sendo uma decisão conhecida do fluxo. O consumidor que recebe 500 não consegue inferir com segurança se houve gravação. Ele precisa consultar o estado.

**Arquivo `tests/Checks/FalhaTests.cs`**

```csharp
using System.Net;
using Aplicacao.Solicitacoes;
using Infra;
using Lote;
using Xunit;

public class FalhaTests
{
    private static void Interromper(Cenario host)
    {
        using var db = host.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TRIGGER bloquear BEFORE INSERT ON auditoria WHEN NEW.codigo=41
            BEGIN SELECT RAISE(ABORT, 'detalhe interno'); END;
            """;
        cmd.ExecuteNonQuery();
    }

    [Fact]
    public async Task HttpNaoVazaDetalhe()
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        Interromper(host);
        var ct = TestContext.Current.CancellationToken;
        using var r = await http.PostAsync("/despesas/41/reembolsos", null, ct);
        Assert.Equal(HttpStatusCode.InternalServerError, r.StatusCode);
        Assert.Equal("application/problem+json", r.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("detalhe interno", await r.Content.ReadAsStringAsync(ct));
        Assert.False(new Registro(host.Banco).Obter(41)!.Reembolsada);
    }

    [Fact]
    public void MantemLinhaConcluidaAntesDaFalha()
    {
        using var host = new Cenario();
        Interromper(host);
        var arquivo = Path.GetTempFileName();
        try
        {
            File.WriteAllText(arquivo, """
                {"despesa":43}
                {"despesa":41}
                {"despesa":999}
                """);
            var dados = new Registro(host.Banco);
            using var texto = new StringWriter();
            Assert.Equal(5, Entrada.Rodar(["lia", arquivo], () => dados, texto));
            Assert.True(dados.Obter(43)!.Reembolsada);
            Assert.False(dados.Obter(41)!.Reembolsada);
            Assert.DoesNotContain("detalhe interno", texto.ToString());
            Assert.DoesNotContain("999", texto.ToString());
        }
        finally { File.Delete(arquivo); }
    }

    [Fact]
    public async Task DuasLeiturasUmaVencedora()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        var a = new Registro(banco);
        var b = new Registro(banco);
        var x = a.Obter(41)!.Reembolsar()!;
        var y = b.Obter(41)!.Reembolsar()!;
        var ct = TestContext.Current.CancellationToken;
        var respostas = await Task.WhenAll(
            Task.Run(() => a.TentarGravar(x, "lia", Canal.Http), ct),
            Task.Run(() => b.TentarGravar(y, "lia", Canal.Arquivo), ct));
        Assert.NotEqual(respostas[0], respostas[1]);
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT canal FROM auditoria";
        Assert.Equal(respostas[0] ? "Http" : "Arquivo", cmd.ExecuteScalar());
    }
}
```

```bash
# Máquina
./m only FalhaTests
./m test
```

Confira três casos novos e 43 no total. Os dois primeiros usam a mesma falha na auditoria em canais distintos. Procure o texto do gatilho no corpo HTTP e na saída do lote. Ele serve ao diagnóstico interno. A aplicação não deve devolvê-lo ao solicitante. Logs e acesso a esses logs são outra preocupação operacional.

O terceiro caso dá a duas tarefas uma leitura antiga de propósito. Mesmo se uma começar a escrever depois que a outra terminar, ambas calcularam o lançamento com a despesa aberta. O teste aceita qualquer vencedora e exige a mesma origem no carimbo. Ele verifica a disputa e deixa de fora medições de carga.

## Exercício · Uma mentira no painel de operações

Troque `return 5` por `return 3` no programa de lote. Rode a classe e decida como Paulo deveria retomar o serviço.

**Resposta comentada.** O agendador agora pode interpretar uma interrupção como um relatório completo com recusas. O teste espera 5. Restaure o código. Neste cenário conhecido, a 43 já foi confirmada. Corrija a causa e reenvie a partir da 41, incluindo a linha que nunca foi lida. Se a posição exata se perdeu, reprocessar a mesma lista devolve repetições para as chaves já ocupadas. Isso protege o lançamento interno. Um serviço de pagamento externo exigiria sua própria garantia.

**A seguir** · [10. Quanto Lia tem a receber](10%20-%20Quanto%20Lia%20tem%20a%20receber.md)
