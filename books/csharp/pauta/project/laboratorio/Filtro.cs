#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false
var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Error);
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
var app = builder.Build();
app.Urls.Add("http://127.0.0.1:0");
var count = 0;
app.MapGet("/fila", (int pagina) => Results.Text(pagina.ToString()))
   .AddEndpointFilter(async (ctx, next) =>
   {
       count++;
       return await next(ctx);
   });
await app.StartAsync();
using var client = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(app.Urls.Single()) };
foreach (var value in new[] { "2", "abc" })
{
    count = 0;
    using var response = await client.GetAsync("/fila?pagina=" + value);
    Console.WriteLine($"{value} HTTP {(int)response.StatusCode} filtro={count}");
}
await app.StopAsync();
