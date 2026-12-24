# 13. A resposta que se perdeu

O Conector enviou o aviso. A loja escreveu “relatório disponível” no painel. Antes de o remetente ouvir o “recebi”, a ligação caiu. Do ponto de vista do Conector, a mesma falta de resposta aconteceria se a loja nem tivesse aberto a mensagem.

## Escolha o instante de interrupção

Se desligarmos a loja antes de ela abrir a mensagem, só testaremos a recuperação de um pedido que ainda não produziu efeito. Queremos interromper a conversa no instante em que insistir já pode produzir um segundo alerta.

![A loja confirma a gravação e perde a resposta. A segunda entrega encontra o evento e responde sem gravar outro alerta.](imagens/aviso.png)

Em `aulas/13.cs`, mantenha duas tabelas. `entradas` responde se reconhecemos a identidade do evento. `alertas` permite contar os efeitos que a tela mostraria. A segunda não tem restrição de unicidade neste experimento. Queremos que um erro na decisão do receptor se torne visível.

## Coloque as duas decisões na mesma transação

```csharp
static partial class Conector
{
    static async Task MontarDestino()
    {
        await using var db = await Abrir();
        const string sql = """
            CREATE TABLE IF NOT EXISTS entradas(evento text PRIMARY KEY, corpo bytea NOT NULL);
            CREATE TABLE IF NOT EXISTS alertas(evento text NOT NULL);
            TRUNCATE entradas, alertas
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        await cmd.ExecuteNonQueryAsync();
    }

    static async Task<bool> Aplicar(string id, byte[] corpo, bool duplicar)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        const string sql = "INSERT INTO entradas VALUES ($1,$2) ON CONFLICT DO NOTHING";
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(corpo);
        int novas = await cmd.ExecuteNonQueryAsync();
        if (novas == 0)
        {
            await using var ler = new NpgsqlCommand("SELECT corpo FROM entradas WHERE evento=$1", db);
            ler.Parameters.AddWithValue(id);
            var anterior = (byte[])(await ler.ExecuteScalarAsync())!;
            if (!anterior.SequenceEqual(corpo)) return false;
        }
        if (novas == 1 || duplicar)
        {
            await using var efeito = new NpgsqlCommand("INSERT INTO alertas VALUES ($1)", db);
            efeito.Parameters.AddWithValue(id);
            await efeito.ExecuteNonQueryAsync();
        }
        await tx.CommitAsync();
        return true;
    }

    static async Task<(long Recebidos, long Aplicados)> Totais()
    {
        await using var db = await Abrir();
        const string sql = "SELECT (SELECT count(*) FROM entradas), (SELECT count(*) FROM alertas)";
        await using var cmd = new NpgsqlCommand(sql, db);
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return (r.GetInt64(0), r.GetInt64(1));
    }

    static async Task Reentregar(bool erro)
    {
        await MontarDestino();
        await using var app = Servidor();
        int visitas = 0;
        Receber(app, async (id, corpo, ctx) =>
        {
            if (!await Aplicar(id, corpo, erro)) { ctx.Response.StatusCode = 409; return; }
            if (Interlocked.Increment(ref visitas) == 1) { ctx.Abort(); return; }
            ctx.Response.StatusCode = 204;
        });
        using var http = await Cliente(app);
        byte[] aviso = "{\"operacao\":7,\"pronto\":true}"u8.ToArray();
        HttpRequestMessage Tentar(byte[] corpo) =>
            Mensagem("evento7", DateTimeOffset.UtcNow.ToUnixTimeSeconds(), corpo);
        try
        {
            using var inesperada = await http.SendAsync(Tentar(aviso));
            throw new Exception("resposta não perdida");
        }
        catch (HttpRequestException) when (visitas == 1) {}
        if (await Totais() != (1, 1)) throw new Exception("primeiro efeito");
        async Task ConferirVinculo()
        {
            await using var db = await Abrir();
            const string sql = "SELECT e.corpo FROM entradas e JOIN alertas a USING(evento) WHERE evento='evento7'";
            await using var cmd = new NpgsqlCommand(sql, db);
            if (await cmd.ExecuteScalarAsync() is not byte[] gravado || !gravado.SequenceEqual(aviso))
                throw new Exception("alerta sem o evento original");
        }
        await ConferirVinculo();
        await Task.Delay(100);
        using var segunda = await http.SendAsync(Tentar(aviso));
        using var trocada = await http.SendAsync(Tentar("{}"u8.ToArray()));
        var totais = await Totais();
        Console.WriteLine($"visitas={visitas} (eventos, alertas)={totais}");
        if ((int)segunda.StatusCode != 204 || (int)trocada.StatusCode != 409 || visitas != 2)
            throw new Exception("confirmação");
        Exigir(totais == (1, 1), "aviso aplicado duas vezes");
        await ConferirVinculo();
    }

    public static Task Aula13(bool erro, string[] args) => Reentregar(erro);
}
```

`ON CONFLICT DO NOTHING` deixa a restrição decidir quem chegou primeiro. Uma inserção devolve um registro afetado. Uma repetição não insere nada. No segundo caso, compare o conteúdo recebido com o que foi armazenado. Uma mensagem com identificador repetido e outro conteúdo não deve receber a confirmação de um efeito que nunca executamos.

Pense nas duas falhas possíveis se separarmos a confirmação. Com a entrada confirmada primeiro, uma parada pode deixar o evento registrado e o painel vazio para sempre. Com o alerta primeiro, uma parada antes de registrar a entrada permite mostrar o mesmo aviso duas vezes. A transação conserva os dois efeitos locais ou nenhum deles.

Uma entrada e um alerta também podem pertencer a eventos diferentes. Antes da repetição e depois dela, una as tabelas pela identidade do evento e compare os bytes recebidos com o aviso original. Se quiser testar essa conferência, grave temporariamente `"evento8"` no alerta. A contagem continua em um de cada e o vínculo falha. Desfaça a troca antes de prosseguir.

## Confirme o que a conexão não conseguiu dizer

```bash
docker compose run --rm -T dev bash montar 13 aula
docker compose run --rm -T dev bash montar 13 erro

./m aula 13
./m erro 13
docker compose run --rm -T dev bash validar 13
```

A primeira entrega é aceita e `ctx.Abort()` interrompe a conexão depois de `Aplicar` confirmar. A prova só aceita o erro de transporte se já viu a primeira visita. Em seguida lê o banco por outra conexão. Essa leitura de investigação pertence ao laboratório. O remetente real não pode consultar as tabelas da outra empresa.

Conte três tentativas e duas entregas aceitas. Espere `visitas=2` nos dois modos. O defeito deixa `(eventos, alertas)=(1, 2)`. Na recuperação, a loja vê o segundo envio, reconhece os bytes e responde 204 sem novo efeito. A terceira chamada de teste tem o mesmo identificador e um corpo incompatível assinado legitimamente. Ela recebe 409 antes de incrementar o contador de visitas aceitas.

## Calcule o custo de insistir

A aula usa uma espera curta e uma repetição para controlar o teste. Uma política real precisa distinguir falhas transitórias de rejeições permanentes, obedecer ao prazo informado pelo serviço, limitar o número de tentativas e espalhar chamadas no tempo. O [guia de falhas transitórias](https://learn.microsoft.com/en-us/azure/architecture/best-practices/transient-faults) ajuda a escolher o intervalo e o orçamento. Conserve o registro de deduplicação pelo menos durante o período em que o parceiro pode reenviar. Defina também o que acontece com uma entrega que esgota o orçamento.

**Nova fronteira.** Se cada alerta iniciar uma mensagem de texto enviada por outro fornecedor, a transação local garante uma única mensagem no telefone?

**Conferência.** A garantia termina na tabela de alertas. Registre a intenção de envio e combine idempotência com o próximo serviço, ou trate resultados ambíguos por conciliação. É possível garantir um efeito local por identificador dentro do prazo de retenção. Isso não torna a rede capaz de prometer uma única entrega.

---

[A assinatura do aviso](12%20-%20A%20assinatura%20do%20aviso.md) · [Sumário](Sum%C3%A1rio.md) · [Quantas consultas cabem no minuto](14%20-%20Quantas%20consultas%20cabem%20no%20minuto.md)
