# 10. Quando todos reagem a um fato

A pousada já sabe avisar que guardou o quarto. A viação sabe responder que não encontrou lugar. Se cada empresa cuidar apenas do próprio balcão, o que precisa acontecer para aquele quarto voltar à venda?

Faça o desenho começando pelo último efeito. O recepcionista precisa de um motivo para liberar o quarto. A recusa da passagem fornece esse motivo. Quem produziu a recusa? Quem deve escutar? Essas perguntas nos dão a direção das setas.

![O hotel anuncia o quarto reservado. A viação consome o aviso e publica a recusa. O hotel consome essa recusa e libera o quarto.](imagens/eventos.png)

## Deixe os participantes reagirem

Uma sequência de transações locais que avança por decisões e pode exigir ações corretivas recebe o nome de *saga*. Na [forma coreografada](https://learn.microsoft.com/en-us/azure/architecture/patterns/saga), os participantes reagem a fatos publicados por outros participantes. A pousada publica “quarto reservado”. A viação publica “lugar recusado”. O hotel continua responsável por decidir o que fazer com a própria reserva.

Neste caminho reduzido ainda não cobramos Nina. Há dois participantes e duas filas. O nome de cada fila indica o tipo de evento. O corpo contém o identificador que permite relacionar as duas pontas. Em um contrato evolutivo, torne explícitos também tipo, versão, identidade do evento e correlação.

## Deixe uma resposta sem leitor

Em `aulas/10.cs`, `Reagir` entrega o texto ao participante e confirma o recebimento depois da reação. O teste escolhe a ordem de execução dos consumidores para que você consiga interromper o fluxo no mesmo ponto. Os dois usam o mesmo canal de teste. A decisão de liberar o quarto vive dentro da reação do hotel.

```csharp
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
```

```bash
docker compose run --rm -T dev bash montar 10 aula
docker compose run --rm -T dev bash montar 10 erro

./m aula 10
./m erro 10
docker compose run --rm -T dev bash validar 10
```

No caminho correto, `poltrona=recusada quarto=livre`. Na contraprova o segundo aviso fica na fila sem ser atendido. A viação pode indicar sucesso no processamento da recusa, o intermediário pode ter confirmado a publicação e a pousada pode continuar com o quarto reservado. A consistência entre as duas visões depende de o segundo passo acontecer.

`Mudar` contém uma condição de estado anterior. Repetir a liberação não transforma uma reserva livre em uma nova reserva. Experimente chamar a mesma mudança duas vezes e observar o retorno booleano. A segunda tentativa deve afetar zero linhas. Antes de interpretar zero como sucesso, confira o estado. Uma linha ausente também produz zero.

## A conta das novas setas

Este exercício isola a distribuição de responsabilidades. A escrita e a publicação aparecem consecutivas para evidenciar os participantes. Para tolerar a queda entre elas, leve a caixa de saída do capítulo 9 a cada publicador. Um consumidor em operação também precisa acompanhar idade e quantidade de mensagens à espera.

Agora inclua pagamento, seguro e transfer. Qual participante sabe se ainda devemos dinheiro a Nina? Poderíamos construir uma visão de consulta alimentada pelos fatos. Outra opção é dar a alguém a responsabilidade explícita de conduzir a sequência. Uma matrícula que depende apenas da confirmação do pagamento é uma boa candidata à reação simples. Uma viagem com devoluções e prazos talvez justifique um coordenador.

---

[Gravar a decisão antes de anunciá-la](09%20-%20Gravar%20a%20decis%C3%A3o%20antes%20de%20anunci%C3%A1-la.md) · [Sumário](Sum%C3%A1rio.md) · [Quem sabe onde a viagem parou](11%20-%20Quem%20sabe%20onde%20a%20viagem%20parou.md)
