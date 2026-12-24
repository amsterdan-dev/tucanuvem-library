using RabbitMQ.Client;

static partial class Viagem
{
    static async Task Trocar(string nome, Func<IChannel, Task> agir,
                               string? volta = null, uint pendentes = 0)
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
        Prova? falha = null;
        try { await agir(canal); }
        catch (Prova e) { falha = e; }
        await canal.CloseAsync();
        await using var leitor = await conexao.CreateChannelAsync();
        for (int i = 0; i < 3; i++)
        {
            if (await leitor.MessageCountAsync(nome) != 0 ||
                (volta != null && await leitor.MessageCountAsync(volta) != pendentes))
                throw new Exception("entrega pendente após fechar o canal");
            if (i < 2) await Task.Delay(100);
        }
        if (falha != null) throw falha;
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
            if (Encoding.UTF8.GetString(a.Body.Span) != "V7" || a.Redelivered || (erro && b is not null))
                throw new Exception("controle da primeira entrega");
            Exigir(b is not null && b.Redelivered && Encoding.UTF8.GetString(b.Body.Span) == "V7",
                   "confirmação antecipada");
            await c.BasicAckAsync(b!.DeliveryTag, false);
        });
    }
}
