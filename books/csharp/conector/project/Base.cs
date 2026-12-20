global using System.Diagnostics;
global using System.Globalization;
global using System.Net;
global using System.Text;
global using System.Text.Json;
global using Npgsql;

sealed class Prova(string motivo) : Exception(motivo);
static partial class Conector
{
    static void Exigir(bool atende, string criterio)
    {
        if (!atende) throw new Prova(criterio);
    }
    static WebApplication Servidor(bool portal = false)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        var app = builder.Build();
        app.Urls.Clear();
        app.Urls.Add(portal ? "http://0.0.0.0:5081" : "http://127.0.0.1:0");
        return app;
    }
    static async Task<HttpClient> Cliente(WebApplication app)
    {
        await app.StartAsync();
        return new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            BaseAddress = new Uri(app.Urls.Single()), Timeout = TimeSpan.FromSeconds(8)
        };
    }
    static string Arquivo(string caminho) =>
        File.ReadAllText(Path.Combine(Environment.GetEnvironmentVariable("MATERIAL") ?? "/livro", caminho));
}
