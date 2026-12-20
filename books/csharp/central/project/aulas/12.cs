using System.Threading.Channels;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

static partial class Central
{
    public sealed class Conversa(Portaria p) : Atendente(p)
    {
        public async Task<Mensagem[]> Depois(string sala, long posicao)
        {
            Autorizar(sala);
            return await Ler(sala, posicao);
        }

        public async Task<long> Dizer(string sala, string pedido, string texto)
        {
            Autorizar(sala);
            long posicao = await Registrar(sala, pedido, texto);
            await Clients.Group(sala).SendAsync("Mudou");
            return posicao;
        }

        public string Ligacao() => Context.ConnectionId;
        public void Cortar() => Context.GetHttpContext()!.Abort();
    }

    static WebApplication Replica(Portaria p)
    {
        var app = AbrirHub(s => s.AddSingleton(p));
        app.MapHub<Conversa>("/sala");
        return app;
    }

    static async Task Atualizar(HubConnection c, Tela tela)
    {
        var lote = await c.InvokeAsync<Mensagem[]>("Depois", "azul", tela.Ate);
        foreach (var m in lote) tela.Receber(m);
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await Preparar();
        await Registrar("azul", "a", "Oi");
        var p = new Portaria();
        await using var app = Replica(p);
        using var http = await Cliente(app);
        await using var c = Conectar(http.BaseAddress!, p.Bia);
        var sinais = Channel.CreateBounded<bool>(1);
        var tres = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int avisos = 0;
        c.On("Mudou", () =>
        {
            sinais.Writer.TryWrite(true);
            if (Interlocked.Increment(ref avisos) == 3) tres.TrySetResult();
        });
        await c.StartAsync();
        var tela = new Tela("azul");
        if (!erro) await c.InvokeAsync("Entrar", "azul");
        await Atualizar(c, tela);
        await c.InvokeAsync<long>("Dizer", "azul", "b", "Cheguei");
        if (erro) await c.InvokeAsync("Entrar", "azul");
        try
        {
            await sinais.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));
            var lote = await c.InvokeAsync<Mensagem[]>("Depois", "azul", tela.Ate);
            // A leitura terminou no servidor. A tela ainda não aplicou o lote.
            await c.InvokeAsync<long>("Dizer", "azul", "c", "Preciso de ajuda");
            await c.InvokeAsync<long>("Dizer", "azul", "d", "Pedido 7");
            await tres.Task.WaitAsync(TimeSpan.FromSeconds(5));
            foreach (var m in lote) tela.Receber(m);
            if (tela.Ate != 2 || !sinais.Reader.TryRead(out _) || sinais.Reader.TryRead(out _))
                throw new Exception("não agrupou os avisos");
            await Atualizar(c, tela);
        }
        catch (TimeoutException) { }
        Console.WriteLine($"na tela={tela.Visiveis.Count}");
        Exigir(tela.Visiveis.Select(m => m.Texto).SequenceEqual(["Oi","Cheguei","Preciso de ajuda","Pedido 7"]), "janela na entrada");
    }
}
