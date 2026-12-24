# 7. A conversa ganha métodos

A atendente chama a ficha 27. O servidor responde “chamada”. Bia continua sentada, olhando uma tela que não mudou. A atendente errou o número ou a tela deixou de ouvir?

Na aula 5 cuidamos dos bytes do WebSocket. Na aula 6 organizamos a espera em uma fila na memória. Agora queremos descrever uma operação do servidor, `Chamar`, e uma operação do cliente, `Convite`. O [SignalR do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/signalr/introduction?view=aspnetcore-10.0) fornece essa conversa por meio de métodos e escolhe entre transportes compatíveis.

## Desenhe duas setas em sentidos diferentes

O [hub](https://learn.microsoft.com/en-us/aspnet/core/signalr/hubs?view=aspnetcore-10.0) é a classe que expõe métodos ao cliente. `Clients.Caller` seleciona a conexão que fez a chamada. Ao invocar `Chamar`, o cliente espera um resultado do método. Para receber `Convite`, registra uma função que pode ser chamada pelo servidor. Uma promessa não substitui a outra.

Em `aulas/07.cs` use o [cliente .NET](https://learn.microsoft.com/en-us/aspnet/core/signalr/dotnet-client?view=aspnetcore-10.0) para testar uma conexão por vez. Instale o receptor antes de `StartAsync`. Um `TaskCompletionSource` permite ao teste aguardar o evento recebido sem depender do instante em que a biblioteca despacha a função. O prazo de três segundos limita a espera por um evento que não chega.

```csharp
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

static partial class Central
{
    public sealed class Balcao : Hub
    {
        public async Task<string> Chamar(string senha)
        {
            await Clients.Caller.SendAsync("Convite", senha);
            return "chamada";
        }
    }

    static WebApplication AbrirHub(Action<IServiceCollection>? incluir = null)
    {
        var b = WebApplication.CreateSlimBuilder();
        b.Logging.ClearProviders();
        b.Services.AddSignalR();
        incluir?.Invoke(b.Services);
        var app = b.Build();
        app.Urls.Clear();
        app.Urls.Add("http://127.0.0.1:0");
        return app;
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        await using var app = AbrirHub();
        app.MapHub<Balcao>("/balcao");
        using var http = await Cliente(app);
        foreach (var meio in new[] { HttpTransportType.WebSockets, HttpTransportType.LongPolling })
        {
            await using var c = new HubConnectionBuilder()
                .WithUrl(new Uri(http.BaseAddress!, "/balcao"), meio).Build();
            var sinal = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            c.On<string>(erro ? "Outro" : "Convite", x => { sinal.TrySetResult(x); });
            await c.StartAsync();
            var resposta = await c.InvokeAsync<string>("Chamar", "27");
            string evento = "ausente";
            try { evento = await sinal.Task.WaitAsync(TimeSpan.FromSeconds(3)); }
            catch (TimeoutException) { }
            Console.WriteLine($"{meio} retorno={resposta} evento={evento}");
            Exigir(resposta == "chamada" && evento == "27", "aviso sem ouvinte");
        }
    }
}
```

```bash
docker compose run --rm -T dev bash montar 07 aula
docker compose run --rm -T dev bash montar 07 erro

./m aula 07
./m erro 07
docker compose run --rm -T dev bash validar 07
```

Na execução correta procure duas linhas com `retorno=chamada evento=27`. Uma usa WebSockets. A outra força Long Polling. A experiência preserva os nomes e o contrato da operação enquanto muda o meio de transmissão. Ela não mede se os dois têm o mesmo custo. O segundo meio precisa renovar pedidos HTTP para continuar recebendo respostas.

Na contraprova a tela se inscreve em `Outro` e o servidor continua chamando `Convite`. `InvokeAsync` termina normalmente. A espera do evento vence e o teste interrompe o primeiro transporte. Acompanhar apenas o retorno do método deixaria a falha invisível.

## Três tipos de confirmação

A conclusão de `SendAsync` no servidor informa a conclusão da operação de envio pela biblioteca. O receptor local confirmou que o cliente executou uma função. A leitura pela pessoa continua sendo uma terceira observação. Se o atendimento precisar desse último recibo, desenhe uma ação explícita na tela e registre a identidade e a posição aceitas. Mesmo um clique não garante compreensão.

O hub é criado para atender chamadas. Evite guardar nele o histórico ou a lista durável de participantes. Para um serviço de fundo avisar uma sala, injete `IHubContext`. Para enviar uma sequência de resultados de uma invocação, examine também o [streaming de SignalR](https://learn.microsoft.com/en-us/aspnet/core/signalr/streaming?view=aspnetcore-10.0).

Em uma votação, o servidor retorna “voto registrado” e manda uma atualização do total aos participantes. Se a atualização se perder, deve registrar o voto novamente? Consulte a identidade da operação original e recupere o total. A resposta individual e o anúncio coletivo têm responsabilidades diferentes.

---

[Quando a tela não acompanha](06%20-%20Quando%20a%20tela%20n%C3%A3o%20acompanha.md) · [Sumário](Sum%C3%A1rio.md) · [Quem pode entrar na sala](08%20-%20Quem%20pode%20entrar%20na%20sala.md)
