var builder = WebApplication.CreateSlimBuilder(args);
builder.Logging.ClearProviders();
var app = builder.Build();
var linha = Environment.GetEnvironmentVariable("LINHA") ?? "Praia";
var versao = Environment.GetEnvironmentVariable("EDICAO") ?? "v1";
var nome = Environment.MachineName;
app.MapGet("/placa", () => $"{linha} {versao} {nome}");
app.MapGet("/vivo", () => File.Exists("/tmp/travado")
    ? Results.StatusCode(503) : Results.Ok());
app.MapGet("/pronto", () => versao == "ruim" || File.Exists("/tmp/espera")
    ? Results.StatusCode(503) : Results.Ok());
app.Urls.Add("http://0.0.0.0:8080");
app.Lifetime.ApplicationStopping.Register(() => Console.WriteLine($"encerrando {nome}"));
Console.WriteLine($"início {nome} {linha} {versao}");
await app.RunAsync();
