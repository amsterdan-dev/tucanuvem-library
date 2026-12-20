# 17. Dois pedidos para a mesma feira

Ana aperta o botão de importar. A tela demora. Um colega em outro computador aperta o mesmo botão. Se o segundo receber “aceito”, ele vai esperar que alguém cumpra aquela promessa. Quem assumiu o segundo pedido?

## Escreva o acordo antes da rota

| Situação do pedido para a feira 17 | Resposta esperada |
| --- | --- |
| A primeira chamada termina a remessa | 200 e a última posição |
| Outra chamada encontra a feira em uso | 409, conflito com o trabalho atual |
| A mesma remessa volta depois do fim | 200 e o mesmo recibo, sem novas linhas |

Antes de repetir o pedido, confira o que o primeiro fez. Uma resposta `202` com o número 30 seria uma promessa de trabalho ainda pendente. Aqui o combinado é `200` com o marco já gravado. Outra conexão precisa encontrar a origem certa, o marco 30 e 30 linhas nesse instante. Se olhássemos só depois da repetição, ela poderia ter feito o trabalho que faltava.

A rota usa uma remessa previamente conhecida pelo servidor. Não recebe caminhos de arquivo do visitante. É um laboratório local, sem autenticação, ligado só à interface de retorno do próprio contêiner. Vamos iniciar o ASP.NET Core em uma porta livre e usar um cliente HTTP real na mesma execução. Assim não precisamos reservar portas no computador do aluno.

## Reserve no lugar que os dois enxergam

Em `aulas/17.cs` implemente `Reservar` com um [bloqueio consultivo do PostgreSQL](https://www.postgresql.org/docs/18/explicit-locking.html#ADVISORY-LOCKS). A chave tem duas partes, o grupo de operações e a feira. A variante `try` responde de imediato se outra sessão detém a chave. Ela só coordena programas que adotam essa convenção. Uma escrita direta em SQL continua sujeita às restrições da tabela e pode ignorar esse acordo.

A importação confirma vários lotes. Uma trava que acabasse com a primeira transação deixaria o restante do trabalho desprotegido. Por isso escolhemos a sessão, mantemos a conexão durante a operação e liberamos a chave na mesma sessão em `finally`. Fechar uma conexão lógica não equivale necessariamente a encerrar a sessão física quando existe um conjunto reutilizável de conexões.

```csharp
using System.Net;
using System.Security.Cryptography;

static partial class Esteira
{
    static WebApplication Servidor()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        var app = builder.Build();
        app.Urls.Clear();
        app.Urls.Add("http://127.0.0.1:0");
        app.MapGet("/vivo", () => Results.NoContent());
        return app;
    }

    static async Task<bool> Reservar(NpgsqlConnection db, int feira, CancellationToken token)
    {
        await using var cmd = new NpgsqlCommand("SELECT pg_try_advisory_lock(17,$1)", db);
        cmd.Parameters.AddWithValue(feira);
        return (bool)(await cmd.ExecuteScalarAsync(token))!;
    }

    public static async Task Aula17(bool erro, string[] args)
    {
        await using var admin = await Abrir();
        await Preparar(admin);
        var entrou = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var seguir = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var app = Servidor();
        string texto = string.Join('\n', Gerar(30));
        string origem = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(texto)));
        app.MapPost("/feiras/17", async (CancellationToken token) =>
        {
            await using var db = await Abrir();
            if (!await Reservar(db, 17, token))
                return erro ? Results.Accepted() : Results.Conflict();
            try
            {
                entrou.TrySetResult();
                await seguir.Task.WaitAsync(token);
                using var arquivo = new StringReader(texto);
                await Importar(db, 17, origem, arquivo, token);
                return Results.Ok(await Ultima(db, 17, origem, token));
            }
            finally
            {
                await using var liberar = new NpgsqlCommand("SELECT pg_advisory_unlock(17,17)", db);
                await liberar.ExecuteNonQueryAsync();
            }
        });
        await app.StartAsync();
        using var cliente = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var primeiro = cliente.PostAsync("/feiras/17", null);
        HttpStatusCode segunda;
        try
        {
            await entrou.Task.WaitAsync(TimeSpan.FromSeconds(5));
            using var disputa = await cliente.PostAsync("/feiras/17", null);
            segunda = disputa.StatusCode;
        }
        finally { seguir.SetResult(); }
        async Task ConferirRecibo(HttpResponseMessage r)
        {
            if (r.StatusCode != HttpStatusCode.OK || await r.Content.ReadAsStringAsync() != "30")
                throw new Exception("resposta sem recibo");
            if (await Ultima(admin, 17, origem) != 30 || await Contar(admin, 17) != 30)
                throw new Exception("gravação diferente do recibo");
            await using var cmd = new NpgsqlCommand(
                "SELECT numero, centavos, saldo, aceita FROM ofertas WHERE feira=17 ORDER BY numero", admin);
            await using var dados = await cmd.ExecuteReaderAsync();
            foreach (string linha in texto.Split('\n'))
            {
                var esperada = Separar(linha);
                if (!await dados.ReadAsync() || dados.GetInt32(0) != esperada.Numero ||
                    dados.GetInt32(1) != esperada.Centavos || dados.GetInt32(2) != esperada.Saldo ||
                    dados.GetBoolean(3) != esperada.Valida)
                    throw new Exception("oferta diferente do arquivo");
            }
        }
        using var resposta = await primeiro;
        await ConferirRecibo(resposta);
        using var repetir = await cliente.PostAsync("/feiras/17", null);
        Console.WriteLine($"disputa={(int)segunda} repetição={(int)repetir.StatusCode}");
        await ConferirRecibo(repetir);
        Exigir(segunda == HttpStatusCode.Conflict, "duplicata aceita");
    }
}
```

## Faça as duas chamadas se encontrarem

A primeira chamada segura a reserva e avisa pelo portão `entrou`. Agora o teste envia a segunda. Só depois da resposta libera a primeira. A espera existe para o ensaio. Em uma aplicação real a rota seguiria direto para a importação. O sinal de [cancelamento da requisição](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/use-http-context?view=aspnetcore-10.0#requestaborted) acompanha a operação. A liberação da reserva precisa poder ocorrer mesmo após a desistência.

```bash
docker compose run --rm -T dev bash montar 17 aula
docker compose run --rm -T dev bash montar 17 erro

./m aula 17
./m erro 17
docker compose run --rm -T dev bash validar 17
```

O defeito devolve 202, apesar de não ter enfileirado trabalho algum. A correção responde 409. O teste vai além dessa disputa. Repete o pedido quando a reserva já foi liberada, lê o corpo 30 e confirma que existem exatamente trinta registros. O código calcula uma identificação SHA-256 dos bytes do texto conhecido. Ela permite comparar conteúdos. Não demonstra quem enviou a remessa.

O número 30 ainda deixa uma dúvida. Se alguém trocar um preço depois da gravação, será que o cliente percebe? Nas duas leituras de controle, o programa usa a conexão administrativa para comparar os quatro campos de cada posição com a entrada conhecida. Essa conferência extra cabe na bancada. O cliente HTTP recebe só o recibo e não tem essa conexão.

## Quando o cliente não pode esperar

Um parceiro perde a conexão após um minuto e a carga pode durar cinco. Como aceitar o pedido sem depender dessa ligação até o fim?

**Desenho possível.** Persistir a solicitação e a identidade da remessa, reservar um identificador de acompanhamento e retornar 202 com o endereço para consulta. Um trabalhador independente assume a obrigação registrada. A consulta distingue espera, execução, conclusão e falha. Nossa rota atual responde só ao fim e usa um conflito explícito durante a disputa. Transformá-la em uma operação durável exige aquele acordo adicional. Antes de aumentar a carga, precisamos de ferramentas para explicar o que consome os recursos durante esses minutos.

---

[Da linha ao lote confirmado](16%20-%20Da%20linha%20ao%20lote%20confirmado.md) · [Sumário](Sum%C3%A1rio.md) · [O retrato da memória](18%20-%20O%20retrato%20da%20mem%C3%B3ria.md)
