# 11. A segunda instância precisa saber

O atendente está ligado à máquina A e Bia está ligada à B. A grava a resposta e avisa suas próprias conexões. No banco aparecem as duas mensagens. No celular de Bia, só a primeira. O que faltou atravessar a distância entre as máquinas?

O cadastro compartilhado resolve onde ler. A outra máquina ainda precisa descobrir **quando** ler. Uma consulta periódica continua sendo uma alternativa. Nesta etapa vamos experimentar uma notificação enviada depois da gravação.

## Um aviso pequeno para uma pergunta precisa

Na transação do capítulo 9 há uma chamada a `pg_notify`. A [regra de NOTIFY](https://www.postgresql.org/docs/18/sql-notify.html) faz com que a notificação emitida na transação só seja entregue depois da confirmação. Se a escrita for revertida, o aviso tampouco será publicado. O conteúdo do sinal aqui é a etiqueta fictícia da sala. Mantenha dados pessoais e texto de mensagens fora dele.

Em outra conexão, [LISTEN](https://www.postgresql.org/docs/18/sql-listen.html) registra interesse no canal. A aplicação Npgsql recebe a notificação ao processar comunicação com o servidor. O [método de espera do Npgsql](https://www.npgsql.org/doc/wait.html) permite aguardar essa comunicação sem emitir consultas só para sondar a conexão.

## Chegue um pouco tarde

Em `aulas/11.cs` grave uma mensagem antes de inscrever a conexão B. Depois da inscrição grave outra pela conexão de escrita. B deve receber um sinal. Quantos fatos ela precisa buscar se ainda não mostrou nenhuma frase?

```csharp
static partial class Central
{
    public static async Task Aula11(bool erro, string[] args)
    {
        await Preparar();
        await Registrar("azul", "a", "Antes");
        await using var b = await Abrir();
        var sinais = new List<string>();
        b.Notification += (_, n) => sinais.Add(n.Payload);
        await Alterar(b, "LISTEN central");
        await Registrar("azul", "b", "Depois");
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(6));
        while (sinais.Count == 0) await b.WaitAsync(prazo.Token);
        await Alterar(b, "UNLISTEN central");
        var itens = await Ler("azul", erro ? 1 : 0);
        Console.WriteLine($"sinais={sinais.Count} fatos={itens.Length}");
        Exigir(sinais.SequenceEqual(["azul"]) &&
            itens.Select(m => m.Texto).SequenceEqual(["Antes","Depois"]), "cursor adiantado na réplica");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 11 aula
docker compose run --rm -T dev bash montar 11 erro

./m aula 11
./m erro 11
docker compose run --rm -T dev bash validar 11
```

A resposta é `sinais=1 fatos=2`. O defeito desloca o cursor para 1 sem que a tela tenha confirmado essa posição. Observe `sinais=1 fatos=1` e `FALHA 11 cursor adiantado na réplica`. A consulta termina com um único registro, embora a entrega do sinal tenha funcionado. Um aviso emitido antes da inscrição não fica guardado para o novo ouvinte.

Uma inicialização robusta confirma a inscrição primeiro e consulta o estado em seguida. Notificações que coincidirem com a leitura podem provocar outra consulta. O cursor e a identificação dos itens devem tornar a sobreposição segura. Se a conexão que ouve o banco cair, refaça a inscrição e recupere o que mudou. Uma leitura periódica de reconciliação limita a espera se nenhum aviso posterior vier.

## Compare com distribuir chamadas do SignalR

A [orientação de escala do SignalR](https://learn.microsoft.com/en-us/aspnet/core/signalr/scale?view=aspnetcore-10.0) discute afinidade de sessão e serviços de distribuição. Um [backplane de Redis](https://learn.microsoft.com/en-us/aspnet/core/signalr/redis-backplane?view=aspnetcore-10.0) pode encaminhar chamadas entre servidores. Distribuir um aviso ao vivo e recompor mensagens de uma conexão já perdida são necessidades diferentes. Continue mantendo um histórico quando a recuperação fizer parte do contrato.

O teste usa duas conexões PostgreSQL, sem instalar um serviço contínuo de retransmissão. Em uma réplica real, um processo de fundo pode ouvir o canal e chamar `IHubContext` para acordar os clientes locais. Verifique a autorização na leitura e monitore o tempo desde a última inscrição saudável. O capítulo seguinte vai mostrar por que até uma inscrição bem-sucedida pode chegar tarde demais.

---

[Mensagens que chegam fora de ordem](10%20-%20Mensagens%20que%20chegam%20fora%20de%20ordem.md) · [Sumário](Sum%C3%A1rio.md) · [O reencontro entre passado e presente](12%20-%20O%20reencontro%20entre%20passado%20e%20presente.md)
