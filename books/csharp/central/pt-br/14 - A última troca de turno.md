# 14. A última troca de turno

Bia já viu a própria pergunta. A ligação cai e o computador que a atendia sai de operação. Durante esse intervalo chegam as duas instruções e uma mensagem para Ivo. Outra máquina recebe a nova conexão. Quais textos devem atravessar essa segunda porta?

Escreva a resposta por extenso antes de consultar os números. “Na portaria.” Depois, “Peça a ficha 27.” A frase “Entrega na loja.” pertence a Ivo. Se ela chegar ao aparelho e apenas ficar escondida pela interface, já houve um erro.

![A instância A entrega a primeira mensagem e a ligação cai. Bia volta pela instância B e pede as posições posteriores à primeira. A nova instância devolve as posições 2 e 3.](imagens/troca.png)

## Escolha o que sobreviverá à parada

As duas aplicações Kestrel usam portas distintas no mesmo processo de ensaio e compartilham o PostgreSQL. A portaria fictícia representa a mesma autoridade de identidade para ambas. A tela permanece viva no cliente. Os grupos e as conexões do primeiro servidor não migram para o segundo. Este roteiro decide explicitamente o novo endereço para testar a recuperação sem depender de um balanceador.

Em `aulas/14.cs` espere a conexão fechar e pare A. Escreva as três mensagens com o cliente fora. Em B, tente ler também a sala verde. Após recompor o histórico, revogue o vínculo de Bia e faça outra tentativa. As negativas precisam ocorrer no servidor.

```csharp
using Microsoft.AspNetCore.SignalR.Client;

static partial class Central
{
    public static async Task Aula14(bool erro, string[] args)
    {
        await Preparar();
        var p = new Portaria();
        await using var a = Replica(p);
        await using var b = Replica(p);
        using var ha = await Cliente(a);
        using var hb = await Cliente(b);
        var tela = new Tela("azul");
        var caiu = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using (var c = Conectar(ha.BaseAddress!, p.Bia))
        {
            c.Closed += _ => { caiu.TrySetResult(); return Task.CompletedTask; };
            await c.StartAsync();
            await c.InvokeAsync("Entrar", "azul");
            await c.InvokeAsync<long>("Dizer", "azul", "a", Historico[0].Texto);
            var inicial = await Atualizar(c, tela);
            if (!inicial.SequenceEqual(Historico.Take(1))) throw new Exception("primeira leitura em A");
            await c.SendAsync("Cortar");
            await caiu.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
        await a.StopAsync();
        await Registrar("verde", "x", Historico[3].Texto);
        await Registrar("azul", "b", Historico[1].Texto);
        await Registrar("azul", "c", Historico[2].Texto);
        await using var nova = Conectar(hb.BaseAddress!, p.Bia);
        var avisoB = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        nova.On("Mudou", () => { avisoB.TrySetResult(); });
        await nova.StartAsync();
        await nova.InvokeAsync("Entrar", "azul");
        bool proibida = await Negada(() => nova.InvokeAsync<Mensagem[]>("Depois", "verde", 0L));
        bool escritaAlheia = await Negada(() =>
            nova.InvokeAsync<long>("Dizer", "verde", "y", "Indevida"));
        var recebidas = await nova.InvokeAsync<Mensagem[]>("Depois", "azul", erro ? 2L : tela.Ate);
        foreach (var m in recebidas) tela.Receber(m);
        var ate = tela.Ate;
        if (erro && (ate != 1 || !recebidas.SequenceEqual([Historico[2]])))
            throw new Exception("controle do primeiro lote em B");
        Console.WriteLine($"primeiro lote em B={string.Join(",", recebidas.Select(m => m.Posicao))}");
        var ajuste = await Atualizar(nova, tela);
        var esperado = erro ? Historico.Skip(1).Take(2) : Enumerable.Empty<Mensagem>();
        if (!ajuste.SequenceEqual(esperado)) throw new Exception("lote da reconciliação");
        if (await nova.InvokeAsync<long>("Dizer", "azul", "c", Historico[2].Texto) != 3)
            throw new Exception("pedido repetido em outra posição");
        await avisoB.Task.WaitAsync(TimeSpan.FromSeconds(5));
        if ((await Atualizar(nova, tela)).Length != 0)
            throw new Exception("reenvio deveria deixar o lote vazio");
        p.Ativa = false;
        bool revogada = await Negada(() => nova.InvokeAsync<Mensagem[]>("Depois", "azul", 0L));
        bool escritaRevogada = await Negada(() =>
            nova.InvokeAsync<long>("Dizer", "azul", "d", "Tarde demais"));
        if (!escritaAlheia || !escritaRevogada ||
            !(await Ler("azul", 0)).SequenceEqual(Historico.Take(3)) ||
            !(await Ler("verde", 0)).SequenceEqual(Historico.Skip(3).Take(1)))
            throw new Exception("escrita sem permissão");
        Console.WriteLine($"primeira volta={ate} final={tela.Ate} outra negada={proibida} revogada={revogada}");
        if (ha.BaseAddress == hb.BaseAddress || !proibida || !revogada)
            throw new Exception("controle da troca de instância");
        if (!tela.Visiveis.SequenceEqual(Historico.Take(3)))
            throw new Exception("tela divergente após a reconciliação");
        Exigir(ate == 3 && recebidas.SequenceEqual(Historico.Skip(1).Take(2)), "troca incompleta");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 14 aula
docker compose run --rm -T dev bash montar 14 erro

./m aula 14
./m erro 14
docker compose run --rm -T dev bash validar 14
```

A consulta de histórico pode funcionar mesmo se a nova conexão nunca entrar no grupo. Para separar os dois efeitos, Bia envia a mesma intenção `c` pela réplica B. O histórico continua com três posições azuis. Observe em `Dizer` que o aviso sai também nas repetições. Se você retirar só a entrada em B, a consulta recupera as frases e a espera pelo aviso termina por prazo. Reponha a entrada.

Confira os lotes recebidos além da tela. Em A queremos apenas 1. Na volta por B, o caminho correto recebe 2 e 3. A reconciliação seguinte precisa voltar vazia, assim como a leitura depois do reenvio de `c`. Se uma resposta repetisse a mensagem 3, a tela poderia descartá-la sem que percebêssemos. No modo defeituoso a primeira leitura em B só traz 3 e a reconciliação ainda deve trazer 2 e 3.

Leia `primeira volta=3 final=3 outra negada=True revogada=True`. O primeiro número é o que foi possível exibir **na primeira recuperação**. O segundo vem depois de uma reconciliação adicional. O teste compara ainda o lote bruto recebido da rede antes de confiar na tela.

Procure `primeiro lote em B=2,3` na execução correta e `primeiro lote em B=3` na contraprova. Um lote vazio também deixaria o cursor em 1. Por isso a contraprova verifica a frase recebida antes de aceitar que o teste reproduziu a lacuna.

A contraprova envia 2 como cursor embora Bia só tenha recebido 1. A frase 3 chega e fica na espera. A posição contínua ainda é 1. Uma segunda consulta feita com o marcador verdadeiro recupera a lacuna. A tela final fica idêntica nas duas execuções. Comparamos as três mensagens completas nos dois caminhos, antes de julgar a primeira recuperação. Se o ajuste alterasse uma frase, teríamos um erro inesperado mesmo com o cursor final em 3. O código 42 fica reservado à troca incompleta da primeira leitura. A pessoa que dependia da primeira resposta teria ficado esperando sem motivo. É por isso que medimos os dois instantes.

Bia não consegue ler a sala verde. Isso prova que também não pode escrever ali? Tentamos enviar um texto pela mesma conexão. Depois retiramos seu vínculo com a azul e tentamos escrever outra vez. Exigimos a recusa de permissão nas duas chamadas. Uma desconexão ou um erro qualquer não responde à pergunta. Por fim, lemos as duas salas no banco para conferir que nenhuma mensagem indevida entrou antes de a recusa chegar à tela.

## Confira a fonte e escolha o transporte

```bash
docker compose exec -T db psql -U postgres -d conversas -v ON_ERROR_STOP=1 -c 'SELECT sala,posicao,texto FROM mensagens ORDER BY sala,posicao'
./m sql -c 'SELECT sala,posicao,texto FROM mensagens ORDER BY sala,posicao'
```

Guarde o resultado antes de repetir o curso. A sequência completa reinicia as tabelas. Confira o nome com `echo "$COMPOSE_PROJECT_NAME"`.

```bash
docker compose run --rm -T dev bash validar
```

Confirme a saída com código zero e `RECUPERADA 14`. Se a sequência parar, mantenha a bancada aberta para investigar a primeira divergência. Depois da conferência, encerre os serviços.

```bash
docker compose down
```

A consulta administrativa deve mostrar três posições azuis e uma verde. A conta de inspeção vê as duas salas. A cliente só pode obter as duas frases que lhe faltavam na azul ao pedir o lote depois de 1.

| Cenário | Ponto de partida | Custo a medir |
| --- | --- | --- |
| Atualizações raras com atraso tolerável | Consulta periódica | Pedidos vazios e atraso |
| Avisos do servidor com respostas ocasionais por HTTP | SSE | Conexões abertas, buffers e retomada |
| Troca nos dois sentidos com protocolo próprio | WebSocket | Fragmentação, limites e controle da fila |
| Operações nomeadas e grupos no ASP.NET Core | SignalR | Transporte negociado, réplicas e reinscrição |

Em uma instalação com balanceador, estude [afinidade de sessão e as exceções documentadas](https://learn.microsoft.com/en-us/aspnet/core/signalr/scale?view=aspnetcore-10.0). Negociar uma conexão em uma máquina e continuar inadvertidamente em outra é um problema diferente de abrir uma conexão nova e recuperar dados após a queda. A bancada cobre o segundo caso. Não mede uma frota real, períodos de retenção ou distribuição contínua de sinais entre máquinas.

Agora imagine uma tela de hospital na troca de turno. Um resumo atual pode mostrar que há três pessoas aguardando. A sequência de orientações para cada paciente exige histórico, acesso individual e retomada. Antes de escolher o transporte, defina o que deve continuar verdadeiro quando a tela voltar. Foi essa decisão que permitiu a Bia encontrar a portaria.

---

[O que fazer quando a conversa cai](13%20-%20O%20que%20fazer%20quando%20a%20conversa%20cai.md) · [Sumário](Sum%C3%A1rio.md)
