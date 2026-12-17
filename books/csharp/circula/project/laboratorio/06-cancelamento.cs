using var stop = new CancellationTokenSource();
Task<string> pending = ReadTitleAsync(stop.Token);

Console.WriteLine($"Terminou antes do cancelamento? {pending.IsCompleted}");
stop.Cancel();

try
{
    Console.WriteLine(await pending);
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Console.WriteLine("A espera recebeu o sinal e foi cancelada.");
}

static async Task<string> ReadTitleAsync(CancellationToken ct)
{
    await Task.Delay(Timeout.InfiniteTimeSpan, ct);
    return "O mapa da lua";
}
