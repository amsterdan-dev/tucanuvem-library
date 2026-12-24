using Microsoft.Extensions.AI;

public record Posicao(string Codigo, int Saldo, DateTimeOffset Instante);
public class Ferramenta(Produto[] permitidos, DateTimeOffset agora)
{
    public int Consultas { get; private set; }
    public Posicao? Direta(string codigo)
    {
        var p = permitidos.SingleOrDefault(x => x.Codigo == codigo);
        if (p == null) return null;
        Consultas++;
        return new(p.Codigo, p.Saldo, agora);
    }

    public Posicao? Executar(string nome, string codigo)
    {
        if (nome != "saldo" || codigo.Length > 16 || Consultas != 0) return null;
        return Direta(codigo);
    }

    public async Task<Posicao?> Perguntar(IChatClient chat, string pergunta, CancellationToken ct)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limite.CancelAfter(TimeSpan.FromSeconds(15));
        var funcao = AIFunctionFactory.Create((string codigo) => Executar("saldo", codigo),
            name: "saldo", description: "Consultar saldo de um código de produto.");
        var r = await chat.GetResponseAsync(pergunta, new ChatOptions {
            Tools = [funcao], MaxOutputTokens = 160,
            Reasoning = new() { Effort = ReasoningEffort.None }
        }, limite.Token);
        var pedidos = r.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().ToList();
        if (pedidos.Count != 1) return null;
        var p = pedidos[0];
        if (p.Arguments is not { Count: 1 } || !p.Arguments.TryGetValue("codigo", out var codigo))
            return null;
        return Executar(p.Name, codigo?.ToString() ?? "");
    }
}
