# 6. O mesmo botão, dois clientes

Você clicou em Sugerir. A resposta demora. O texto enviado estava errado ou o serviço parou? Seria útil poder encomendar uma resposta conhecida e decidir exatamente quando ela chega. Vamos começar pelo consumidor.

**Em `src/Resma.Web/Resma.Web.csproj`, substitua**

```xml
</Project>
```

**Por**

```xml
  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.AI" Version="11.1.0" />
    <PackageReference Include="OllamaSharp" Version="5.5.7" />
  </ItemGroup>
</Project>
```

**Arquivo `src/Resma.Web/Leitura/LeitorDeMensagem.cs`**

```csharp
using Microsoft.Extensions.AI;

public class LeitorDeMensagem(IChatClient chat)
{
    public async Task<string> Ler(string texto, CancellationToken ct)
    {
        var resposta = await chat.GetResponseAsync(
            "Quantas embalagens o cliente pede? " + texto,
            new ChatOptions { MaxOutputTokens = 120,
                Reasoning = new() { Effort = ReasoningEffort.None } }, ct);
        return resposta.Text;
    }
}
```

Leia o construtor primário `LeitorDeMensagem(IChatClient chat)` como um pedido de ajuda. Para criar o leitor, alguém precisa fornecer um objeto que saiba conversar. O registro abaixo ensina ao contêiner de injeção de dependências do ASP.NET Core como fabricar esse objeto. Aqui “contêiner” é um registro de serviços C# dentro do processo. O contêiner Docker, que iniciamos no terminal, isola o processo inteiro.

`IChatClient` descreve a capacidade que precisamos. `await` permite ao servidor atender outros pedidos durante a espera. `ct` leva o aviso de cancelamento até o transporte. O registro abaixo associa um cliente compartilhado ao contrato. O leitor nasce a cada resolução. Guarde a mensagem na variável local da chamada. Se fosse um campo do cliente compartilhado, duas conversas poderiam se misturar.

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
var builder = WebApplication.CreateBuilder(args);
```

**Por**

```csharp
using Microsoft.Extensions.AI;
using OllamaSharp;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IChatClient>(_ =>
    new OllamaApiClient(new Uri("http://modelo:11434"), "qwen3:0.6b"));
builder.Services.AddTransient<LeitorDeMensagem>();
```

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
app.Run();
```

**Por**

```csharp
app.MapPost("/sugestoes", async (string texto, LeitorDeMensagem leitor, CancellationToken ct)
    => await leitor.Ler(texto, ct));
app.Run();
```

Esta rota de bancada recebe texto fictício na consulta. Não a use com dados pessoais. Vamos retirá-la antes de guardar conversas.

**Em `src/Resma.Web/Pages/Mesa.cshtml.cs`, substitua**

```csharp
    public void OnPost()
```

**Por**

```csharp
    public async Task OnPostSugerirAsync([FromServices] LeitorDeMensagem leitor)
    {
        if (Texto is not { Length: > 0 and <= 4000 }) { Aviso = "Revise a mensagem."; return; }
        try { Aviso = await leitor.Ler(Texto, HttpContext.RequestAborted); }
        catch (HttpRequestException) { Aviso = "Modelo indisponível. Continue à mão."; }
    }

    public void OnPost()
```

**Em `src/Resma.Web/Pages/Mesa.cshtml`, substitua**

```cshtml
<button>Calcular</button>
```

**Por**

```cshtml
<button>Calcular</button>
<button asp-page-handler="Sugerir" formnovalidate>Sugerir</button>
```

O segundo botão permite tentar a leitura antes de conhecer a quantidade. Ele muda o destino desse envio para `?handler=Sugerir`. Depois da resposta, use **Calcular**. Deve voltar ao cálculo comum mesmo que a barra de endereços ainda mostre o manipulador de sugestão. É por isso que demos ao formulário do capítulo 3 o destino explícito `/mesa` e mantivemos o token antifalsificação com `asp-antiforgery="true"`. Teste outra vez sem JavaScript no capítulo 9. `formnovalidate` só afeta o navegador. A verificação do texto continua no servidor.

## Fazer a demora acontecer quando quisermos

O dublê guarda cada conversa inteira para inspecionar também as instruções do sistema. `Entradas` simplifica a leitura da última mensagem de cada chamada. Por enquanto deixe `Preparada` e `AntesDeResponder` vazias. Mais tarde vamos devolver uma chamada de ferramenta ou pausar uma resposta exatamente durante uma edição. Guarde mensagens só nestes testes com dados fictícios.

**Arquivo `tests/Resma.Tests/Eco.cs`**

```csharp
using Microsoft.Extensions.AI;

public class Eco(string resposta, int espera = 0) : IChatClient
{
    public List<ChatMessage[]> Chamadas { get; } = [];
    public ChatResponse? Preparada { get; init; }
    public Func<CancellationToken,Task>? AntesDeResponder { get; set; }
    public bool Cancelado { get; private set; }
    public List<string> Entradas { get; } = [];
    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var lote = messages.ToArray();
        Chamadas.Add(lote);
        Entradas.Add(lote.Last().Text);
        try
        {
            if (AntesDeResponder != null) await AntesDeResponder(cancellationToken);
            await Task.Delay(espera, cancellationToken);
        }
        catch (OperationCanceledException) { Cancelado = true; throw; }
        if (Preparada != null) return Preparada;
        return new(new ChatMessage(ChatRole.Assistant, resposta))
            { FinishReason = ChatFinishReason.Stop };
    }
    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public object? GetService(Type type, object? key = null) => null;
    public void Dispose() { }
}

public class Transporte
{
    [Fact]
    public async Task Cancelar()
    {
        using var eco = new Eco("simulado", 5000);
        using var parar = new CancellationTokenSource();
        var tarefa = new LeitorDeMensagem(eco).Ler("duas resmas", parar.Token);
        parar.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => tarefa);
        Assert.Contains("duas resmas", Assert.Single(eco.Entradas));
    }
}
```

`./m testar` deve terminar sem esperar os cinco segundos do dublê. Tire temporariamente o argumento de cancelamento da chamada ao chat. O teste agora espera e reclama da exceção ausente. Restaure e repita. Com `./m modelo texto` e `./m web`, abra a mesa, informe a quantidade 7 e peça uma sugestão para “duas resmas”. A saída muda e o 7 continua lá. Em B, `docker compose exec modelo ollama ps` deve listar o modelo recém-usado.

**Decida.** Podemos dizer que cancelar economizou todos os tokens restantes?

**Conferência.** O teste observa o cliente e a interrupção da espera. O servidor pode ter concluído trabalho antes de receber o aviso. Precisamos medir do outro lado para responder. O próximo obstáculo é comparar “duas resmas” com uma resposta que pode ocupar um parágrafo.

[Sumário](Sum%C3%A1rio.md) · [Um objeto bem formado pode estar errado](07%20-%20Um%20objeto%20bem%20formado%20pode%20estar%20errado.md)
