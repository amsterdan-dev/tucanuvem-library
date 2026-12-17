using System.Threading.Channels;
using Microsoft.Extensions.Hosting;

namespace Fluxo;

public sealed class Caixa(int capacidade)
{
    private readonly Channel<Aviso> fila = Channel.CreateBounded<Aviso>(new BoundedChannelOptions(capacidade)
    {
        FullMode = BoundedChannelFullMode.Wait,
        SingleReader = true
    });

    public bool Tentar(Aviso aviso) => fila.Writer.TryWrite(aviso);
    public ValueTask Esperar(Aviso aviso, CancellationToken ct) => fila.Writer.WriteAsync(aviso, ct);
    public IAsyncEnumerable<Aviso> Ler(CancellationToken ct) => fila.Reader.ReadAllAsync(ct);
    public void Fechar() => fila.Writer.TryComplete();
}

public sealed class Plantao(Caixa caixa, Func<Aviso, CancellationToken, Task> enviar) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var aviso in caixa.Ler(stoppingToken))
            await enviar(aviso, stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        caixa.Fechar();
        try
        {
            if (ExecuteTask is not null) await ExecuteTask.WaitAsync(cancellationToken);
        }
        finally { await base.StopAsync(cancellationToken); }
    }
}
