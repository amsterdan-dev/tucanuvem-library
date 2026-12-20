using Npgsql;

record Pedido(Guid Oficina, Guid Id, string? Cliente, DateTimeOffset Horario);

static class Agenda
{
    public static WebApplication Criar(string endereco)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        var banco = new NpgsqlConnectionStringBuilder
        {
            Host = builder.Configuration["DB_HOST"] ?? "db",
            Database = "oficina",
            Username = "balcao",
            Password = File.ReadAllText("/chaves/api").Trim(),
            Timeout = 2,
            CommandTimeout = 2
        };
        builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(banco.ConnectionString));
        builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(20));
        var app = builder.Build();
        app.Urls.Add(endereco);
        Origem.Configurar(app);
        app.MapGet("/versao", () => Results.Text(Identidade.Versao));
        app.MapGet("/viva", () => Results.Ok());
        app.MapGet("/pronta", Pronta);
        if (builder.Configuration["SIMULAR"] == "1")
            app.Use(async (ctx, next) =>
            {
                if (HttpMethods.IsPost(ctx.Request.Method) && ctx.Request.Headers["X-Avaria"] == "1")
                {
                    ctx.Response.StatusCode = 503;
                    return;
                }
                await next(ctx);
            });
        if (builder.Configuration["SIMULAR"] == "1")
            app.MapGet("/ocupados", () => Results.Text(Volatile.Read(ref Pausa.Ocupados).ToString()));
        app.MapPost("/agendamentos", Reservar);
        return app;
    }

    static async Task<IResult> Pronta(NpgsqlDataSource db, IConfiguration cfg, CancellationToken ct)
    {
        try
        {
            await using var cmd = db.CreateCommand(cfg["CANAL"] == "web"
                ? "SELECT canal FROM agenda LIMIT 1" : "SELECT 1 FROM agenda LIMIT 1");
            await cmd.ExecuteScalarAsync(ct);
            return Results.Ok();
        }
        catch (Exception e) when (e is NpgsqlException or TimeoutException)
        {
            return Results.StatusCode(503);
        }
    }

    static async Task<IResult> Reservar(Pedido p, NpgsqlDataSource db, IConfiguration cfg, HttpRequest req, CancellationToken ct)
    {
        if (p.Oficina == Guid.Empty || p.Id == Guid.Empty ||
            string.IsNullOrWhiteSpace(p.Cliente) || p.Cliente.Length > 60 ||
            p.Horario == default || p.Horario.Ticks % TimeSpan.TicksPerMinute != 0)
            return Results.BadRequest();

        await using var gravar = db.CreateCommand(cfg["CANAL"] == "web" ? """
            INSERT INTO agenda (oficina, pedido, cliente, horario, canal)
            VALUES ($1, $2, $3, $4, 'web') ON CONFLICT DO NOTHING
            """ : """
            INSERT INTO agenda (oficina, pedido, cliente, horario)
            VALUES ($1, $2, $3, $4) ON CONFLICT DO NOTHING
            """);
        gravar.Parameters.AddWithValue(p.Oficina);
        gravar.Parameters.AddWithValue(p.Id);
        gravar.Parameters.AddWithValue(p.Cliente);
        gravar.Parameters.AddWithValue(p.Horario.UtcDateTime);
        if (await gravar.ExecuteNonQueryAsync(ct) == 1)
        {
            if (cfg["SIMULAR"] == "1" && req.Headers["X-Pausa"] == "1")
            {
                var vida = req.HttpContext.RequestServices.GetRequiredService<IHostApplicationLifetime>();
                await Pausa.Aguardar(vida.ApplicationStopping, ct);
            }
            return Results.Json(p, statusCode: 201);
        }

        await using var ler = db.CreateCommand("""
            SELECT 1 FROM agenda WHERE oficina = $1 AND pedido = $2
                AND cliente = $3 AND horario = $4
            """);
        ler.Parameters.AddWithValue(p.Oficina);
        ler.Parameters.AddWithValue(p.Id);
        ler.Parameters.AddWithValue(p.Cliente);
        ler.Parameters.AddWithValue(p.Horario.UtcDateTime);
        return await ler.ExecuteScalarAsync(ct) is null ? Results.Conflict() : Results.Ok(p);
    }
}
