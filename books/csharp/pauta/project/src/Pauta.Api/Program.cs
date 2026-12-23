var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Pauta");
if (string.IsNullOrWhiteSpace(connection))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("Configure ConnectionStrings:Pauta.");
    builder.Services.AddSingleton<TicketStore>();
    builder.Services.AddSingleton<ITickets, MemoryTickets>();
}
else
{
    builder.Services.AddSingleton(_ => Npgsql.NpgsqlDataSource.Create(connection));
    builder.Services.AddSingleton<ITickets, PgTickets>();
}
builder.Services.AddOptions<Limits>()
    .BindConfiguration("Pauta")
    .Validate(x => x.MaxTitle is >= 1 and <= 200, "MaxTitle deve estar entre 1 e 200.")
    .ValidateOnStart();
builder.Services.AddSingleton<Rules>();
builder.Services.Configure<Microsoft.AspNetCore.Routing.RouteHandlerOptions>(
    options => options.ThrowOnBadRequest = false);
builder.Services.AddScoped(sp => new Actions(
    sp.GetRequiredService<ITickets>(), sp.GetRequiredService<Rules>()));
var host = builder.Configuration["Pauta:Host"] ?? "minimal";
if (host == "mvc") builder.Services.AddControllers();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
        ctx.ProblemDetails.Extensions["requestId"] = ctx.HttpContext.TraceIdentifier;
});
builder.Services.AddAccess();
builder.Services.AddWork();
builder.Services.AddContract();
var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.MapGet("/laboratorio/falha", IResult () =>
        throw new InvalidOperationException("Simulação local"));
}
app.UseRouting();

app.Use(async (context, next) =>
{
    var request = context.Request;
    var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
    var id = context.TraceIdentifier;
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Pauta-Id"] = id;
        return Task.CompletedTask;
    });
    app.Logger.LogInformation("Entrada {Id} {Method} rota {Route}",
        id, request.Method, route ?? "sem rota");

    var start = System.Diagnostics.Stopwatch.GetTimestamp();
    try
    {
        await next(context);
    }
    finally
    {
        var duration = System.Diagnostics.Stopwatch.GetElapsedTime(start);
        app.Logger.LogInformation("Fim do trecho {Id} com status provisório {Status} em {Ms} ms. Cancelada {Aborted}",
            id, context.Response.StatusCode, duration.TotalMilliseconds,
            context.RequestAborted.IsCancellationRequested);
    }
});

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapWork();
app.MapLab();
if (host == "mvc") app.MapControllers();
else if (host == "minimal") app.MapTickets();
else throw new InvalidOperationException("Pauta:Host deve ser minimal ou mvc.");
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.Run();
