using RabbitMQ.Client;

static partial class Viagem
{
    static async Task<bool> Mudar(string dono, string id, string de, string para)
    {
        await using var db = await Abrir(dono);
        return await Alterar(db, "UPDATE mov SET estado=$3 WHERE id=$1 AND estado=$2", id, de, para) == 1;
    }

    static async Task Reagir(IChannel canal, string fila, Func<string, Task> reagir)
    {
        var aviso = await canal.BasicGetAsync(fila, false) ?? throw new Exception("sem evento");
        await reagir(Encoding.UTF8.GetString(aviso.Body.Span));
        await canal.BasicAckAsync(aviso.DeliveryTag, false);
    }

    public static async Task Aula10(bool erro, string[] args)
    {
        await Preparar();
        const string saida = "viagem.quarto", volta = "viagem.recusa";
        await Trocar(saida, async c =>
        {
            await c.QueueDeclareAsync(volta, durable: true, exclusive: false, autoDelete: false);
            await c.QueuePurgeAsync(volta);
            await Iniciar("hotel", "V7", "reservado");
            await Enviar(c, saida, "V7");
            await Reagir(c, saida, async id =>
            {
                await Iniciar("onibus", id, "recusada");
                await Enviar(c, volta, id);
            });
            if (!erro) await Reagir(c, volta, async id =>
            {
                await Mudar("hotel", id, "reservado", "livre");
            });
        });
        var quarto = await Estado("hotel", "V7");
        Console.WriteLine($"poltrona=recusada quarto={quarto}");
        Exigir(quarto == "livre" && await Estado("onibus", "V7") == "recusada", "quarto esquecido");
    }
}
