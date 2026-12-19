using StackExchange.Redis;

static partial class Placar
{
    public static async Task Aula10(bool erro, string[] args)
    {
        await Preparar();
        using var origem = await Conexao();
        using var replica = await Conexao();
        var canal = RedisChannel.Literal("placar.rodada");
        var sub = replica.GetSubscriber();
        var viu = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await sub.SubscribeAsync(canal, (_, _) => { viu.TrySetResult(); });
        await origem.GetSubscriber().PublishAsync(canal, "rodada");
        await viu.Task.WaitAsync(TimeSpan.FromSeconds(5));
        int local = (await Diario())[^1].Total;
        await sub.UnsubscribeAsync(canal);
        await LanceNovo("b", "lago", 1);
        long ouvintes = await origem.GetSubscriber().PublishAsync(canal, "rodada");
        if (!erro) local = (await Diario())[^1].Total;
        Console.WriteLine($"ouvintes={ouvintes} pontos locais={local}");
        Exigir(ouvintes == 0 && local == 13, "aviso ausente");
    }
}
