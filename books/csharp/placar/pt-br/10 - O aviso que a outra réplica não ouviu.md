# 10. O aviso que a outra réplica não ouviu

O telão principal e o aplicativo da arquibancada guardam cada um uma cópia local do total. Quando há correção, um aviso manda as duas telas consultar a mesa de novo. Durante uma troca de rede, uma das telas perde o aviso. Nenhuma outra correção ocorre. Quando ela voltará a mostrar o valor certo?

Se a única oportunidade de atualização era o aviso perdido, talvez nunca. Vamos observar essa diferença usando duas conexões e uma sequência em que a ausência do ouvinte é conhecida.

## Faça o aviso chegar uma vez

O [Pub/Sub do Redis](https://redis.io/docs/latest/develop/pubsub/) permite publicar em um canal para os clientes inscritos naquele momento. O publicador não recebe um comprovante de que cada aplicativo aplicou a alteração. A entrega nesse modelo é no máximo uma vez. A queda de um assinante não cria uma caixa de entrada para ele ler mais tarde.

Em `aulas/10.cs` estabeleça uma assinatura e uma primeira publicação de controle. Espere a função do assinante confirmar o recebimento. Só depois retire a inscrição. Esse primeiro envio evita confundir uma configuração quebrada com a perda que queremos demonstrar.

```csharp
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
```

```bash
docker compose run --rm -T dev bash montar 10 aula
docker compose run --rm -T dev bash montar 10 erro

./m aula 10
./m erro 10
docker compose run --rm -T dev bash validar 10
```

Na bancada isolada, a segunda publicação retorna zero ouvintes. A correção de Lago já está gravada. No caminho saudável o cliente consulta a mesa depois do intervalo e chega a 13. No modo defeituoso ele mantém 12. Uma conexão com o Redis pode estar perfeitamente disponível e ainda faltar àquele processo um fato ocorrido no passado.

A retirada da assinatura reproduz o período sem receptor. Não simulamos aqui um pacote perdido no cabo. O resultado que importa é o mesmo para a política de atualização. A réplica precisa conseguir se recuperar sem depender de um novo aviso.

## Estabeleça a conta da desatualização

Se o aplicativo consulta a fonte na entrada e depois a cada 30 segundos, um aviso perdido pode manter a informação antiga até a próxima consulta bem-sucedida. Se a consulta falhar, esse limite precisa ser revisto. Mostre a hora da última atualização e escolha quando deixar de exibir um valor antigo.

Para receber cada alteração individual, um registro durável de eventos ou uma estrutura com histórico e posição de leitura pode ser mais adequada. O diário da mesa já fornece essa capacidade para o torneio. Para uma tela que só quer o valor atual, juntar vários avisos em uma nova consulta evita trabalho desnecessário.

Compare dois casos. Uma réplica perde o aviso de mudança de pontuação. Outra perde uma revogação de acesso. Ainda aceitaria o mesmo intervalo de desatualização? Para acesso sensível, verifique a autorização no ponto de uso. O canal de notificações não deve ser o único responsável por retirar uma permissão.

---

[Um pedido de cada vez](09%20-%20Um%20pedido%20de%20cada%20vez.md) · [Sumário](Sum%C3%A1rio.md) · [Muitas chamadas, uma viagem de rede](11%20-%20Muitas%20chamadas%2C%20uma%20viagem%20de%20rede.md)
