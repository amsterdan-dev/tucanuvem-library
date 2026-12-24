using RabbitMQ.Client;

static partial class Viagem
{
    static async Task<bool> Mudar(string dono, string id, string de, string para)
    {
        await using var db = await Abrir(dono);
        return await Alterar(db, "UPDATE mov SET estado=$3 WHERE id=$1 AND estado=$2", id, de, para) == 1;
    }

    static async Task<bool> LiberarQuarto(string id)
    {
        if (await Mudar("hotel", id, "reservado", "livre")) return true;
        return await Estado("hotel", id) == "livre";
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
                if (await Estado("onibus", id) != "recusada") throw new Exception("decisão incompatível");
                await Enviar(c, volta, id);
            });
            if (!erro) await Reagir(c, volta, async id =>
            {
                if (!await LiberarQuarto(id)) throw new Exception("recusa sem reserva conciliada");
            });
            var aguardando = await c.MessageCountAsync(volta);
            Console.WriteLine($"recusas na fila={aguardando}");
            if (aguardando != (erro ? 1u : 0u)) throw new Exception("controle da fila de recusa");
        }, volta, erro ? 1u : 0u);
        var quarto = await Estado("hotel", "V7");
        Console.WriteLine($"poltrona=recusada quarto={quarto}");
        if (erro && (quarto != "reservado" || await Estado("onibus","V7") != "recusada"))
            throw new Exception("controle da recusa");
        Exigir(quarto == "livre" && await Estado("onibus", "V7") == "recusada", "quarto esquecido");
        if (await LiberarQuarto("V8") || !await LiberarQuarto("V7") ||
            await Estado("hotel", "V7") != "livre")
            throw new Exception("quarto ausente ou já liberado");
    }
}
