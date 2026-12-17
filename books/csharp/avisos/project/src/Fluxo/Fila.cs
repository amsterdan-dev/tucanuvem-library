using RabbitMQ.Client;
using System.Text;

namespace Fluxo;

public sealed class Fila : IAsyncDisposable
{
    private readonly IConnection conexao;
    private readonly IChannel canal;
    public string Nome { get; }
    public string Erros => Nome + ".erros";

    private Fila(IConnection conexao, IChannel canal, string nome)
    {
        this.conexao = conexao;
        this.canal = canal;
        Nome = nome;
    }

    public static async Task<Fila> Conectar(string nome, CancellationToken ct)
    {
        var fabrica = new ConnectionFactory
        {
            HostName = "broker",
            UserName = "aluno",
            Password = Environment.GetEnvironmentVariable("FILA_CHAVE")
                ?? throw new InvalidOperationException("Prepare a bancada."),
            AutomaticRecoveryEnabled = false
        };
        var conexao = await fabrica.CreateConnectionAsync(ct);
        try
        {
            var opcoes = new CreateChannelOptions(true, true);
            var canal = await conexao.CreateChannelAsync(opcoes, ct);
            var fila = new Fila(conexao, canal, nome);
            foreach (var alvo in new[] { fila.Nome, fila.Erros })
                await canal.QueueDeclareAsync(alvo, durable: true, exclusive: false,
                    autoDelete: false, arguments: new Dictionary<string, object?> { ["x-queue-type"] = "classic" },
                    cancellationToken: ct);
            return fila;
        }
        catch
        {
            await conexao.DisposeAsync();
            throw;
        }
    }

    public async Task Publicar(string destino, string corpo, CancellationToken ct)
    {
        var props = new BasicProperties { Persistent = true, ContentType = "application/json" };
        await canal.BasicPublishAsync("", destino, mandatory: true, basicProperties: props,
            body: Encoding.UTF8.GetBytes(corpo), cancellationToken: ct);
    }

    public async Task<Entrega?> Obter(string origem, CancellationToken ct)
    {
        var item = await canal.BasicGetAsync(origem, autoAck: false, cancellationToken: ct);
        return item is null ? null : new Entrega(item.DeliveryTag,
            Encoding.UTF8.GetString(item.Body.Span), item.Redelivered);
    }

    public async Task Confirmar(Entrega entrega, CancellationToken ct) =>
        await canal.BasicAckAsync(entrega.Tag, multiple: false, cancellationToken: ct);

    public async Task ExcluirTeste(CancellationToken ct)
    {
        if (!Nome.StartsWith("teste-", StringComparison.Ordinal)) throw new InvalidOperationException();
        await canal.QueueDeleteAsync(Nome, cancellationToken: ct);
        await canal.QueueDeleteAsync(Erros, cancellationToken: ct);
    }

    public async ValueTask DisposeAsync()
    {
        try { await canal.DisposeAsync(); }
        finally { await conexao.DisposeAsync(); }
    }
}

public sealed record Entrega(ulong Tag, string Corpo, bool Reentregue);
