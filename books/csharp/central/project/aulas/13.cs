using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.Http.Connections;

static partial class Central
{
    public static async Task Aula13(bool erro, string[] args)
    {
        await Preparar();
        var p = new Portaria();
        await using var app = Replica(p);
        using var http = await Cliente(app);
        var voltou = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var c = new HubConnectionBuilder()
            .WithUrl(new Uri(http.BaseAddress!, "/sala"), o =>
            {
                o.Headers.Add("X-Sessao", p.Bia);
                o.Transports = HttpTransportType.WebSockets;
            })
            .WithAutomaticReconnect([TimeSpan.Zero, TimeSpan.FromSeconds(1)]).Build();
        var aviso = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        c.On("Mudou", () => { aviso.TrySetResult(); });
        c.Reconnected += _ => { voltou.TrySetResult(); return Task.CompletedTask; };
        await c.StartAsync();
        await c.InvokeAsync("Entrar", "azul");
        string inicio = await c.InvokeAsync<string>("Ligacao");
        var tela = new Tela("azul");
        await Registrar("azul", "a", "Pergunta");
        await Atualizar(c, tela);
        if (!tela.Visiveis.SequenceEqual([new Mensagem("azul", 1, "Pergunta")]))
            throw new Exception("pergunta inicial");
        await c.SendAsync("Cortar");
        await voltou.Task.WaitAsync(TimeSpan.FromSeconds(10));
        string atual = await c.InvokeAsync<string>("Ligacao");
        await Registrar("azul", "b", "Resposta");
        await c.InvokeAsync("Entrar", "azul");
        if (!erro) await Atualizar(c, tela);
        Console.WriteLine($"conexão mudou={inicio != atual} visíveis={tela.Visiveis.Count}");
        Exigir(inicio != atual && tela.Visiveis.SequenceEqual([
            new Mensagem("azul", 1, "Pergunta"), new Mensagem("azul", 2, "Resposta")
        ]), "retorno sem histórico");
        await c.InvokeAsync<long>("Dizer", "azul", "c", "Ainda está aí?");
        await aviso.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Atualizar(c, tela);
        if (tela.Ate != 3 || tela.Visiveis.Last().Texto != "Ainda está aí?")
            throw new Exception("grupo não retomado");
        Console.WriteLine("posição após o aviso=3");
    }
}
