# 9. O lote parou na segunda linha

Paulo chega com três papéis. Na frente há a despesa 43, atrás a 41 e por último o número 999. O banco recusa o carimbo da 41. Ele precisa reenviar os três? Pode prometer a Lia que nada aconteceu?

Cubra as respostas abaixo e escreva o estado que espera encontrar em outra conexão. A resposta depende de uma escolha do capítulo anterior. Onde começa e termina a transação?

Para cada papel, anote se chegou a ser lido, se deixou um pagamento e o que o relatório dirá ao reenviar **o arquivo inteiro** depois de retirar a causa da falha. No último papel, distinga um código desconhecido de uma linha que ninguém chegou a ler.

## Duas escalas de falha

Cada linha confirmada encerra uma transação. O arquivo inteiro atravessa várias. A 43 sobrevive. A 41 volta a ficar aberta. A linha 999 nem chega ao caso de uso. Uma importação que exigisse “tudo ou nada” precisaria de outro contrato e outro limite de transação.

| Incidente | Continuação | Sinal para quem opera |
| --- | --- | --- |
| Linha fora do formato | Ler a próxima | Invalida, saída final 3 |
| Despesa já paga | Ler a próxima | Repetido, saída final 3 |
| Outro titular ou despesa desconhecida | Ler a próxima | Proibido ou Inexistente, saída final 3 |
| Falha de acesso ao arquivo | Interromper | Saída 4 |
| Falha SQLite, pagamento ignorado sem registro anterior ou carimbo ausente | Interromper | Saída 5 |

Um erro técnico pode interromper o processo depois de avisos de negócio. O código final representa a interrupção. As linhas anteriores continuam no relatório. Em `MantemLinhaConcluidaAntesDaFalha`, exija a primeira linha, `1 43 Registrado`, seguida do aviso de armazenamento. Um relatório vazio também esconderia o detalhe interno e o código 999, mas deixaria Paulo sem saber qual operação terminou. Confira o que ficou registrado antes de retomar.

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
        catch (Exception erro) when (erro is Microsoft.Data.Sqlite.SqliteException or PagamentoAusenteException or CarimboAusenteException)
        {
            saida.WriteLine("Falha de armazenamento. Confira as linhas já processadas.");
            return 5;
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
```

O executável já conhece a implementação que escolheu. Tratar tanto a falha informada pelo SQLite quanto a falta do carimbo aqui é uma dependência deliberada do programa externo. Se precisarmos trocar o banco e distribuir essa tradução por muitos consumidores, podemos definir uma falha de armazenamento estável e traduzi-la no adaptador. Hoje a aplicação permanece livre do tipo do provedor.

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
            Assert.Equal(new[] { "1 43 Registrado", "Falha de armazenamento. Confira as linhas já processadas." },
                texto.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));

            using var db = host.Banco.Abrir();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "DROP TRIGGER bloquear";
            cmd.ExecuteNonQuery();
            cmd.CommandText = """
                CREATE TRIGGER silenciar BEFORE INSERT ON auditoria WHEN NEW.codigo=41
                BEGIN SELECT RAISE(IGNORE); END;
                """;
            cmd.ExecuteNonQuery();
            Assert.Equal(5, Entrada.Rodar(["lia", arquivo], () => dados, TextWriter.Null));
            Assert.False(dados.Obter(41)!.Reembolsada);
            cmd.CommandText = "DROP TRIGGER silenciar";
            cmd.ExecuteNonQuery();
            using var retomada = new StringWriter();
            Assert.Equal(3, Entrada.Rodar(["lia", arquivo], () => dados, retomada));
            Assert.Equal(new[] { "1 43 Repetido", "2 41 Registrado", "3 999 Inexistente" },
                retomada.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
            Assert.True(dados.Obter(41)!.Reembolsada);
            cmd.CommandText = "SELECT count(*) FROM pagamentos";
            Assert.Equal(2L, cmd.ExecuteScalar());
        }
        finally { File.Delete(arquivo); }
    }

    [Fact]
    public async Task SemPagamentoNaoHaRepeticao()
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        using var db = host.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TRIGGER omitir BEFORE INSERT ON pagamentos WHEN NEW.codigo=41
            BEGIN SELECT RAISE(IGNORE); END;
            """;
        cmd.ExecuteNonQuery();

        var dados = new Registro(host.Banco);
        var ct = TestContext.Current.CancellationToken;
        using var falha = await http.PostAsync("/despesas/41/reembolsos", null, ct);
        Assert.Equal(HttpStatusCode.InternalServerError, falha.StatusCode);
        var arquivo = Path.GetTempFileName();
        try
        {
            File.WriteAllText(arquivo, """
                {"despesa":41}
                {"despesa":43}
                """);
            using var texto = new StringWriter();
            Assert.Equal(5, Entrada.Rodar(["lia", arquivo], () => dados, texto));
            Assert.DoesNotContain("Repetido", texto.ToString());
            Assert.DoesNotContain("43", texto.ToString());
            Assert.False(dados.Obter(41)!.Reembolsada);
            Assert.False(dados.Obter(43)!.Reembolsada);
            cmd.CommandText = "SELECT COUNT(*) FROM auditoria";
            Assert.Equal(0L, cmd.ExecuteScalar());

            cmd.CommandText = "DROP TRIGGER omitir";
            cmd.ExecuteNonQuery();
            Assert.Equal(0, Entrada.Rodar(["lia", arquivo], () => dados, TextWriter.Null));
            using var nova = await http.PostAsync("/despesas/41/reembolsos", null, ct);
            Assert.Equal(HttpStatusCode.Conflict, nova.StatusCode);
            cmd.CommandText = "SELECT COUNT(*) FROM auditoria WHERE canal='Arquivo'";
            Assert.Equal(2L, cmd.ExecuteScalar());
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

    [Fact]
    public async Task GanhadorAssociado()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        using var rendezvous = new Barrier(2);
        var ct = TestContext.Current.CancellationToken;
        var r = await Task.WhenAll(CanalReal(Canal.Http), CanalReal(Canal.Arquivo));
        var vencedor = Assert.Single(r, x => x.s.Situacao == Situacao.Registrado);
        Assert.Single(r, x => x.s.Situacao == Situacao.Repetido);
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT p.codigo, p.centavos, a.canal
            FROM pagamentos p LEFT JOIN auditoria a ON a.codigo=p.codigo
            """;
        using var linhas = cmd.ExecuteReader();
        Assert.True(linhas.Read());
        Assert.Equal(41, linhas.GetInt32(0));
        Assert.Equal(4280, linhas.GetInt32(1));
        Assert.Equal(vencedor.canal.ToString(), linhas.GetString(2));
        Assert.False(linhas.Read());

        Task<(Canal canal, Resposta s)> CanalReal(Canal canal) => Task.Run(() =>
        {
            var registro = new DepoisDaLeitura(new Registro(banco), rendezvous);
            return (canal, new Solicitar(registro).Executar(41, "lia", canal));
        }, ct);
    }

    private sealed class DepoisDaLeitura(IRegistro interno, Barrier ambos) : IRegistro
    {
        public Dominio.Despesa? Obter(int codigo)
        {
            var item = interno.Obter(codigo);
            if (!ambos.SignalAndWait(TimeSpan.FromSeconds(10)))
                throw new TimeoutException("Faltou a outra leitura");
            return item;
        }

        public bool TentarGravar(Dominio.Lancamento item, string pessoa, Canal canal) =>
            interno.TentarGravar(item, pessoa, canal);
    }
}
```

```bash
# Máquina
./m only FalhaTests
./m test
```

Confira cinco casos novos e 48 no total. Os dois primeiros usam a mesma falha na auditoria em canais distintos. Procure o texto do gatilho no corpo HTTP e na saída do lote. Ele serve ao diagnóstico interno. A aplicação não deve devolvê-lo ao solicitante. Logs e acesso a esses logs são outra preocupação operacional.

Em `SemPagamentoNaoHaRepeticao`, o gatilho silencia a primeira escrita. Aqui o arquivo começa pela 41 e termina na 43. Antes de rodar, preveja o que aconteceria se toda inserção sem efeito significasse repetição. A API devolveria 409. O lote anunciaria a 41 como repetida, gravaria a 43 e sairia com 3. O teste exige 500 no celular e interrupção com 5 no lote, sem pagamentos nem carimbos. Retiramos o gatilho, repetimos o mesmo arquivo e obtemos saída zero e dois carimbos de arquivo. Só agora o novo pedido da 41 pelo celular encontra um pagamento e recebe 409.

`DuasLeiturasUmaVencedora` dá a duas tarefas uma leitura antiga de propósito. Mesmo se uma começar a escrever depois que a outra terminar, ambas calcularam o lançamento com a despesa aberta. O teste aceita qualquer vencedora e exige a mesma origem no carimbo. Ele verifica a disputa e deixa de fora medições de carga.

## Duas pessoas podem ouvir “registrado”?

`DuasLeiturasUmaVencedora` conversa diretamente com o banco. Imagine que `Solicitar` anuncie sucesso mesmo quando a gravação responde `false`, qualquer que seja o canal. O teste anterior perceberia?

`GanhadorAssociado` faz os pedidos passarem pelo caso de uso. `DepoisDaLeitura` guarda a resposta de cada consulta até as duas terminarem. A barreira funciona como uma porta que abre quando chegam dois participantes. Ela garante as duas leituras, mas deixa em aberto qual canal vai perder a gravação. Se um faltar, a espera tem limite e o teste falha. Nenhuma conexão fica presa durante a espera.

**Diagnóstico.** `DuasLeiturasUmaVencedora` ainda passaria. Em `GanhadorAssociado`, os dois leram a despesa aberta. Só um pode anunciar `Registrado`. O canal dessa resposta precisa coincidir com a linha da 41 de 4.280 centavos. Uma contagem correta no banco deixaria passar duas promessas de sucesso.

**Retomada dos três papéis.** O teste troca a pane por uma inserção ignorada. Essa tentativa também interrompe o lote com 5 e mantém a 41 aberta. Para a retomada, retira o segundo gatilho e prepara uma saída vazia para distinguir as duas tentativas. O arquivo e o banco continuam os mesmos. Reenviar tudo depois do reparo produz `Repetido` na 43, `Registrado` na 41 e `Inexistente` no 999. Dessa vez o lote termina com 3, pois conseguiu ler até o fim e houve recusas.

## Exercício · Uma mentira no painel de operações

Troque `return 5` por `return 3` no programa de lote. Rode a classe e decida como Paulo deveria retomar o serviço.

**Resposta comentada.** O agendador agora pode interpretar uma interrupção como um relatório completo com recusas. Tanto `MantemLinhaConcluidaAntesDaFalha` quanto `SemPagamentoNaoHaRepeticao` esperam 5 na interrupção. Restaure o código. Corrija a causa antes de retomar. No primeiro teste, a 43 já foi confirmada. Reinicie na 41 e inclua a 999, que ficou por ler. No segundo, a falha chegou logo na primeira linha. Reenvie o arquivo inteiro com a 41 e a 43. Se a posição exata se perdeu, reprocessar a mesma lista devolve repetições para as chaves já ocupadas. Isso protege o lançamento interno. Um serviço de pagamento externo exigiria sua própria garantia.

**A seguir** · [10. Quanto Lia tem a receber](10%20-%20Quanto%20Lia%20tem%20a%20receber.md)
