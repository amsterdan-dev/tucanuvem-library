# 13. O que fazer quando a conversa cai

Bia passa por um trecho sem sinal. O indicador de conexão fica vermelho e depois verde. Durante a espera, a atendente respondeu. A luz verde é suficiente para que Bia veja a resposta?

Vamos separar a volta em três momentos. Reconstruir a conexão. Refazer a participação nas salas ainda permitidas. Buscar o que falta desde a última posição que a tela realmente consegue reproduzir.

## Observe a identidade mudar

No arquivo `aulas/13.cs` escolhemos WebSockets para o teste e configuramos [reconexão automática do cliente .NET](https://learn.microsoft.com/en-us/aspnet/core/signalr/dotnet-client?view=aspnetcore-10.0). A lista admite uma primeira tentativa imediata e uma segunda depois de um segundo. Essa configuração trata uma conexão estabelecida que foi perdida. Se o primeiro `StartAsync` falhar, a aplicação precisa decidir separadamente como iniciar outra tentativa.

O método `Cortar` aborta o transporte no servidor. Usamos `SendAsync` para iniciar esse cenário sem depender de uma resposta do próprio método que encerra a conexão. A função registrada em `Reconnected` acorda a prova. Só depois buscamos o novo identificador no servidor.

```csharp
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.Http.Connections;

static partial class Central
{
    public static async Task Aula13(bool erro, string[] args)
    {
        await Preparar();
        var p = new Portaria();
        await using var app = Replica(p);
        using var http = await Cliente(app);
        var voltou = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var c = new HubConnectionBuilder()
            .WithUrl(new Uri(http.BaseAddress!, "/sala"), o =>
            {
                o.Headers.Add("X-Sessao", p.Bia);
                o.Transports = HttpTransportType.WebSockets;
            })
            .WithAutomaticReconnect([TimeSpan.Zero, TimeSpan.FromSeconds(1)]).Build();
        var aviso = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        c.On("Mudou", () => { aviso.TrySetResult(); });
        c.Reconnected += _ => { voltou.TrySetResult(); return Task.CompletedTask; };
        await c.StartAsync();
        await c.InvokeAsync("Entrar", "azul");
        string inicio = await c.InvokeAsync<string>("Ligacao");
        var tela = new Tela("azul");
        await Registrar("azul", "a", "Pergunta");
        await Atualizar(c, tela);
        if (!tela.Visiveis.SequenceEqual([new Mensagem("azul", 1, "Pergunta")]))
            throw new Exception("pergunta inicial");
        await c.SendAsync("Cortar");
        await voltou.Task.WaitAsync(TimeSpan.FromSeconds(10));
        string atual = await c.InvokeAsync<string>("Ligacao");
        await Registrar("azul", "b", "Resposta");
        await c.InvokeAsync("Entrar", "azul");
        if (!erro) await Atualizar(c, tela);
        Console.WriteLine($"conexão mudou={inicio != atual} visíveis={tela.Visiveis.Count}");
        Exigir(inicio != atual && tela.Visiveis.SequenceEqual([
            new Mensagem("azul", 1, "Pergunta"), new Mensagem("azul", 2, "Resposta")
        ]), "retorno sem histórico");
        await c.InvokeAsync<long>("Dizer", "azul", "c", "Ainda está aí?");
        await aviso.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Atualizar(c, tela);
        if (tela.Ate != 3 || tela.Visiveis.Last().Texto != "Ainda está aí?")
            throw new Exception("grupo não retomado");
        Console.WriteLine("posição após o aviso=3");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 13 aula
docker compose run --rm -T dev bash montar 13 erro

./m aula 13
./m erro 13
docker compose run --rm -T dev bash validar 13
```

Antes da queda, o teste exige a pergunta na posição 1. Na volta, comparamos sala, posição e texto das duas falas. Só contar duas linhas deixaria passar uma resposta trocada. A resposta é gravada **depois de o transporte voltar e antes da nova entrada na sala**. Escolhemos esse intervalo porque podemos reproduzi-lo sem disputar milissegundos com a reconexão. O próximo capítulo cobre uma escrita com a cliente totalmente desconectada.

`conexão mudou=True visíveis=2` demonstra a nova ligação e a recomposição do texto. O defeito também reconecta e entra na sala. Sem a releitura, exibe só a pergunta. Se o teste verificasse apenas o evento `Reconnected`, ele passaria nos dois caminhos.

A segunda posição também chegaria por consulta direta se esquecêssemos a nova entrada no grupo. Por isso há uma terceira fala. As duas primeiras foram gravadas diretamente no banco, sem sinal do hub. Só depois de recuperar o histórico chamamos `Dizer` e aguardamos o aviso antes da próxima consulta. Retire apenas a segunda chamada a `Entrar`. A tela ainda chega a duas mensagens, mas a espera pelo aviso expira. Restaure a inscrição e procure `posição após o aviso=3`.

## Quanto esforço a biblioteca pode poupar?

A [configuração do SignalR](https://learn.microsoft.com/en-us/aspnet/core/signalr/configuration?view=aspnetcore-10.0) inclui tempos de atividade, limites e reconexão com estado. Quando suportada e habilitada nas duas pontas, a reconexão com estado pode usar confirmações e buffers para cobrir uma ausência curta. Nosso teste usa a reconexão comum. O histórico durável continua necessário quando a conexão precisa cair em outra instância ou quando a ausência excede o que cabe no buffer.

Em uma aplicação móvel, um período sem rede pode durar horas. Pare as tentativas depois de um orçamento razoável, aguarde uma oportunidade de retorno e espalhe a retomada entre os clientes para evitar uma rajada. Mostre na interface quando o histórico ainda está sendo recomposto. Deixe explícito se um texto digitado aguarda envio, foi aceito ou teve resultado incerto.

Em uma cópia de estudo, insira `p.Ativa = false;` logo após registrar “Resposta” e antes de chamar `Entrar` novamente. Rode `./m aula 13`. Procure `sem permissão` na exceção do cliente. Remova a linha e repita a aula até obter `posição após o aviso=3`. A ação segura é recusar a inscrição. Voltar a ter sinal não ressuscita uma autorização que deixou de existir.

---

[O reencontro entre passado e presente](12%20-%20O%20reencontro%20entre%20passado%20e%20presente.md) · [Sumário](Sum%C3%A1rio.md) · [A última troca de turno](14%20-%20A%20%C3%BAltima%20troca%20de%20turno.md)
