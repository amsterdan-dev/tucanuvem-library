using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

static partial class Central
{
    public sealed class Portaria(bool falha = false)
    {
        public readonly string Bia = Guid.NewGuid().ToString("N");
        public readonly string Ivo = Guid.NewGuid().ToString("N");
        public volatile bool Ativa = true;
        public bool Pode(string? chave, string sala) =>
            (chave == Bia && Ativa && (sala == "azul" || falha)) ||
            (chave == Ivo && sala == "verde");
    }

    public class Atendente(Portaria entrada) : Hub
    {
        protected void Autorizar(string sala)
        {
            var chave = Context.GetHttpContext()?.Request.Headers["X-Sessao"].ToString();
            if (!entrada.Pode(chave, sala)) throw new HubException("sem permissão");
        }

        public async Task Entrar(string sala)
        {
            Autorizar(sala);
            await Groups.AddToGroupAsync(Context.ConnectionId, sala);
        }

        public string Testar(string sala)
        {
            Autorizar(sala);
            return sala;
        }
    }

    static HubConnection Conectar(Uri url, string chave) =>
        new HubConnectionBuilder().WithUrl(new Uri(url, "/sala"),
            o => o.Headers.Add("X-Sessao", chave)).Build();

    static async Task<bool> Negada(Func<Task> tarefa)
    {
        try { await tarefa(); return false; }
        catch (HubException e) when (e.Message.Contains("sem permissão")) { return true; }
    }

    public static async Task Aula08(bool erro, string[] args)
    {
        var entrada = new Portaria(erro);
        await using var app = AbrirHub(s => s.AddSingleton(entrada));
        app.MapHub<Atendente>("/sala");
        using var http = await Cliente(app);
        await using var c = Conectar(http.BaseAddress!, entrada.Bia);
        await c.StartAsync();
        await c.InvokeAsync("Entrar", "azul");
        bool outra = await Negada(() => c.InvokeAsync("Entrar", "verde"));
        entrada.Ativa = false;
        bool revogada = await Negada(() => c.InvokeAsync<string>("Testar", "azul"));
        Console.WriteLine($"vizinha barrada={outra} revogação respeitada={revogada}");
        Exigir(outra && revogada, "sala indevida");
    }
}
