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
