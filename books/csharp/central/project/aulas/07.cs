using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

static partial class Central
{
    public sealed class Balcao : Hub
    {
        public async Task<string> Chamar(string senha)
        {
            await Clients.Caller.SendAsync("Convite", senha);
            return "chamada";
        }
    }

    static WebApplication AbrirHub(Action<IServiceCollection>? incluir = null)
    {
        var b = WebApplication.CreateSlimBuilder();
        b.Logging.ClearProviders();
        b.Services.AddSignalR();
        incluir?.Invoke(b.Services);
        var app = b.Build();
        app.Urls.Clear();
        app.Urls.Add("http://127.0.0.1:0");
        return app;
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        await using var app = AbrirHub();
        app.MapHub<Balcao>("/balcao");
        using var http = await Cliente(app);
        foreach (var meio in new[] { HttpTransportType.WebSockets, HttpTransportType.LongPolling })
        {
            await using var c = new HubConnectionBuilder()
                .WithUrl(new Uri(http.BaseAddress!, "/balcao"), meio).Build();
            var sinal = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            c.On<string>(erro ? "Outro" : "Convite", x => { sinal.TrySetResult(x); });
            await c.StartAsync();
            var resposta = await c.InvokeAsync<string>("Chamar", "27");
            string evento = "ausente";
            try { evento = await sinal.Task.WaitAsync(TimeSpan.FromSeconds(3)); }
            catch (TimeoutException) { }
            Console.WriteLine($"{meio} retorno={resposta} evento={evento}");
            Exigir(resposta == "chamada" && evento == "27", "aviso sem ouvinte");
        }
    }
}
