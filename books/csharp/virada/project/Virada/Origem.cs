using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

static class Origem
{
    public static async Task<bool> Conferir()
    {
        async Task<string> Observar(string proxy)
        {
            var builder = WebApplication.CreateBuilder();
            builder.Logging.SetMinimumLevel(LogLevel.Warning);
            await using var app = builder.Build();
            app.Urls.Add("http://127.0.0.1:0");
            app.Configuration["PROXY"] = proxy;
            Configurar(app);
            await app.StartAsync();
            try
            {
                using var http = new HttpClient(new SocketsHttpHandler { UseProxy = false })
                    { Timeout = TimeSpan.FromSeconds(4) };
                http.DefaultRequestHeaders.Add("X-Forwarded-For", "192.0.2.8");
                http.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
                return (await http.GetStringAsync(app.Urls.Single() + "/origem")).Trim();
            }
            finally { await app.StopAsync(); }
        }

        var direta = await Observar("192.0.2.10");
        var autorizada = await Observar("127.0.0.1");
        Console.WriteLine($"direta={direta} autorizada={autorizada}");
        return direta == "http 127.0.0.1" && autorizada == "https 192.0.2.8";
    }

    public static void Configurar(WebApplication app)
    {
        if (app.Configuration["PROXY"] is not string ip) return;
        var opcoes = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor |
                               ForwardedHeaders.XForwardedProto,
            ForwardLimit = 1,
            RequireHeaderSymmetry = true
        };
        var porta = IPAddress.Parse(ip);
        opcoes.KnownProxies.Clear();
        opcoes.KnownIPNetworks.Clear();
        opcoes.KnownProxies.Add(porta);
        app.UseForwardedHeaders(opcoes);
        app.MapGet("/origem", (HttpContext c) =>
            Results.Text($"{c.Request.Scheme} {c.Connection.RemoteIpAddress}\n"));
    }
}
