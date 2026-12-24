# 8. Uma mensagem que espera pelo leitor

O hotel reservou o quarto às 23h58. A equipe que emite as passagens começa a trabalhar à meia-noite. Ficar segurando a linha até alguém atender é uma opção. Deixar um recado que alguém terá de buscar é outra. Quem se responsabiliza pelo recado durante os dois minutos?

Vamos acrescentar um intermediário, o RabbitMQ. O produtor publica uma mensagem. Uma fila a mantém disponível para consumo. O consumidor recebe a entrega e informa quando terminou. Há duas promessas nessa conversa. Confundi-las pode fazer um pedido desaparecer.

## Procure os dois comprovantes

Quando o intermediário confirma uma publicação, ele responde ao produtor sobre aquela publicação. Quando o consumidor confirma uma entrega, ele permite ao intermediário retirar a mensagem. A [documentação de confirmações do RabbitMQ](https://www.rabbitmq.com/docs/confirms) separa os dois sentidos. O primeiro recibo não diz que Nina conseguiu uma poltrona.

Em `aulas/08.cs` abra o canal com confirmações de publicação e acompanhamento das confirmações. A mensagem é persistente e a fila durável. A rota usa a troca padrão do RabbitMQ com o nome da fila como destino. `mandatory` ajuda a detectar uma mensagem que não encontrou rota. A durabilidade em um único contêiner de treino tem limites. Não há redundância entre máquinas.

```csharp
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
```

`Trocar` limpa a fila antes de cada prova. É uma preparação destrutiva limitada à bancada. A senha local nasce em `broker` e o cliente a lê de um volume montado para leitura. Nenhum pedido traz dados pessoais. Para uma instalação real, use credenciais por serviço, direitos mínimos, transporte protegido e uma política de recuperação do intermediário.

## Interrompa quem está lendo

```bash
docker compose run --rm -T dev bash montar 08 aula
docker compose run --rm -T dev bash montar 08 erro

./m aula 08
./m erro 08
docker compose run --rm -T dev bash validar 08
```

O consumidor de teste busca uma entrega por vez. Para representar uma falha antes do efeito, devolve a primeira com `BasicNackAsync` e pede nova entrega. O corpo precisa continuar sendo V7. A indicação de reentrega acompanha a segunda tentativa. No caminho defeituoso, o consumidor confirmou cedo demais. Ao buscar novamente, a fila não tem mais o pedido.

Uma fila com zero mensagens prontas ainda pode ter uma entrega nas mãos de alguém. `Trocar` fecha o canal do consumidor. Se ele esqueceu a confirmação final, o intermediário pode devolver a mensagem à fila. Outro canal consulta a contagem três vezes, com pausas de 100 ms, sem limpar a fila de novo. É uma observação curta em uma fila isolada. Ela não garante o que acontecerá depois, nem identifica cada confirmação em um sistema com vários consumidores.

Por isso `Trocar` guarda a falha didática `Prova` até conferir a fila. Se ainda houver trabalho onde esperávamos zero, o ensaio para por outro motivo. Até a falha de propósito precisa ocorrer nas condições combinadas.

Guarde uma cópia de `08.cs` fora de `aulas`. Em `aulas/08.cs`, comente só a linha que chama `BasicAckAsync` com `b!.DeliveryTag`. Rode `./m aula 08`. Mesmo com `voltou=True`, procure `entrega pendente após fechar o canal`. Restaure a linha.

Ainda em `aulas/08.cs`, mude apenas o último argumento de `BasicNackAsync` para `false`. Rode `./m aula 08` e procure `voltou=False` e `FALHA 08 confirmação antecipada`. Por que a mesma mensagem de falha? O teste percebe que faltou a reentrega. No modo `erro` houve uma confirmação antes da hora. Na alteração manual houve uma rejeição sem reposição. Duas decisões diferentes produziram o mesmo sintoma.

Restaure `true` e confira `RECUPERADA 08` com `docker compose run --rm -T dev bash validar 08`. `Trocar` limpa a fila e o programa envia outra V7. A mensagem descartada na execução anterior continua perdida. Sem uma política adicional de encaminhamento, podemos terminar sem uma entrega recuperável. Uma fila que recebe mensagens problemáticas exige acompanhamento e ferramentas para decidir sobre cada caso. Recolocar indefinidamente uma mensagem inválida na fila principal pode consumir toda a capacidade do serviço.

## Um detalhe que o balcão torna óbvio

Imagine que o atendente já imprimiu o bilhete quando perde a conexão, antes de confirmar o recado. A próxima pessoa pode receber a mesma solicitação. A [orientação de confiabilidade do RabbitMQ](https://www.rabbitmq.com/docs/reliability) recomenda preparar o consumidor para repetições. A marca de reentrega é uma pista. A identidade da operação de negócio é o que permitirá reconhecer duas publicações distintas da mesma intenção.

Agora olhe para o outro lado da fila. Quem garante que o hotel conseguiu deixar o recado depois de gravar a reserva? Essa é a janela que vamos abrir a seguir.

---

[Quanto tempo ainda temos](07%20-%20Quanto%20tempo%20ainda%20temos.md) · [Sumário](Sum%C3%A1rio.md) · [Gravar a decisão antes de anunciá-la](09%20-%20Gravar%20a%20decis%C3%A3o%20antes%20de%20anunci%C3%A1-la.md)
