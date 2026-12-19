using Microsoft.AspNetCore.SignalR.Client;

static partial class Central
{
    public static async Task Aula14(bool erro, string[] args)
    {
        await Preparar();
        var p = new Portaria();
        await using var a = Replica(p);
        await using var b = Replica(p);
        using var ha = await Cliente(a);
        using var hb = await Cliente(b);
        var tela = new Tela("azul");
        var caiu = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using (var c = Conectar(ha.BaseAddress!, p.Bia))
        {
            c.Closed += _ => { caiu.TrySetResult(); return Task.CompletedTask; };
            await c.StartAsync();
            await c.InvokeAsync("Entrar", "azul");
            await c.InvokeAsync<long>("Dizer", "azul", "a", Historico[0].Texto);
            await Atualizar(c, tela);
            await c.SendAsync("Cortar");
            await caiu.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
        await a.StopAsync();
        await Registrar("verde", "x", Historico[3].Texto);
        await Registrar("azul", "b", Historico[1].Texto);
        await Registrar("azul", "c", Historico[2].Texto);
        await using var nova = Conectar(hb.BaseAddress!, p.Bia);
        await nova.StartAsync();
        await nova.InvokeAsync("Entrar", "azul");
        bool proibida = await Negada(() => nova.InvokeAsync<Mensagem[]>("Depois", "verde", 0L));
        var recebidas = await nova.InvokeAsync<Mensagem[]>("Depois", "azul", erro ? 2L : tela.Ate);
        foreach (var m in recebidas) tela.Receber(m);
        var ate = tela.Ate;
        await Atualizar(nova, tela);
        p.Ativa = false;
        bool revogada = await Negada(() => nova.InvokeAsync<Mensagem[]>("Depois", "azul", 0L));
        Console.WriteLine($"primeira volta={ate} final={tela.Ate} outra negada={proibida} revogada={revogada}");
        Exigir(ha.BaseAddress != hb.BaseAddress && proibida && revogada && ate == 3 &&
            recebidas.SequenceEqual(Historico.Skip(1).Take(2)) &&
            tela.Visiveis.SequenceEqual(Historico.Take(3)), "troca incompleta");
    }
}
