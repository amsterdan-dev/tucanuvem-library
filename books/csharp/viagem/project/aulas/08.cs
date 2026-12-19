using RabbitMQ.Client;

static partial class Viagem
{
    static async Task Trocar(string nome, Func<IChannel, Task> agir)
    {
        var factory = new ConnectionFactory
        {
            HostName = "broker", UserName = "aluno",
            Password = (await File.ReadAllTextAsync("/chave/local")).Trim()
        };
        await using var conexao = await factory.CreateConnectionAsync();
        await using var canal = await conexao.CreateChannelAsync(new CreateChannelOptions(true, true));
        await canal.QueueDeclareAsync(nome, durable: true, exclusive: false, autoDelete: false);
        await canal.QueuePurgeAsync(nome);
        await agir(canal);
    }

    static async Task Enviar(IChannel c, string fila, string texto) =>
        await c.BasicPublishAsync("", fila, true, new BasicProperties { Persistent = true },
            Encoding.UTF8.GetBytes(texto));

    public static async Task Aula08(bool erro, string[] args)
    {
        const string fila = "viagem.teste";
        await Trocar(fila, async c =>
        {
            await Enviar(c, fila, "V7");
            var a = await c.BasicGetAsync(fila, false) ?? throw new Exception("sem entrega");
            if (erro) await c.BasicAckAsync(a.DeliveryTag, false);
            else await c.BasicNackAsync(a.DeliveryTag, false, true);
            var b = await c.BasicGetAsync(fila, false);
            Console.WriteLine($"voltou={b?.Redelivered == true}");
            Exigir(b is not null && b.Redelivered && Encoding.UTF8.GetString(b.Body.Span) == "V7",
                   "confirmação antecipada");
            await c.BasicAckAsync(b!.DeliveryTag, false);
        });
    }
}
