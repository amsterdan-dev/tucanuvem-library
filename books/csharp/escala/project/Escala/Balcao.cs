using Npgsql;

record Solicitacao(string? Pessoa, string? Chave);

static class Balcao
{
    public static WebApplication Criar(NpgsqlDataSource fonte, string nome, string endereco)
    {
        var builder = WebApplication.CreateBuilder(Array.Empty<string>());
        builder.Configuration["HTTP_PORTS"] = "";
        builder.WebHost.UseUrls(endereco);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        var app = builder.Build();
        app.MapGet("/pronto", () => Results.Text(nome));
        app.MapPost("/turnos/final/saidas", async (Solicitacao pedido) =>
        {
            if (string.IsNullOrWhiteSpace(pedido.Pessoa) || pedido.Pessoa.Length > 60 ||
                pedido.Pessoa.Contains('\0') ||
                string.IsNullOrWhiteSpace(pedido.Chave) || pedido.Chave.Length > 80 ||
                pedido.Chave.Contains('\0'))
                return Results.BadRequest();
            try
            {
                var r = await Pedidos.Sair(fonte, "final", pedido.Pessoa, pedido.Chave);
                int status = r.Resultado switch
                {
                    "liberada" => 200,
                    "ausente" => 404,
                    _ => 409
                };
                return Results.Json(r, statusCode: status);
            }
            catch (PostgresException e) when (e.SqlState is "55P03" or "40P01" or "40001")
            {
                return Results.StatusCode(503);
            }
        });
        return app;
    }

    public static async Task<int> Servir(NpgsqlDataSource fonte)
    {
        string nome = Environment.GetEnvironmentVariable("BALCAO") ?? "local";
        await using var app = Criar(fonte, nome, "http://0.0.0.0:8080");
        await app.RunAsync();
        return 0;
    }
}
