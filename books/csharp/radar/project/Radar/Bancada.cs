using System.Net;

static class Bancada
{
    public static async Task<int> Rodar(Action<WebApplication> mapear,
        Func<HttpClient, Task<int>> prova)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var app = builder.Build();
        mapear(app);
        await app.StartAsync();
        try
        {
            using var cliente = new HttpClient(new SocketsHttpHandler { UseProxy = false })
            {
                BaseAddress = new Uri(app.Urls.Single()),
                Timeout = TimeSpan.FromSeconds(15)
            };
            return await prova(cliente);
        }
        finally { await app.StopAsync(); }
    }
}
