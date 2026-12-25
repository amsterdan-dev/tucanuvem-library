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
