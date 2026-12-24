# 24. Até onde uma ferramenta pode ir?

O código do produto já está na ficha. Para consultar o saldo, basta achar o produto e ler o campo. O que muda se o modelo escolher a função? Ele pode pedir outro código, esquecer de chamar ou insistir na mesma operação. Vamos medir esse risco com um limite de uma consulta.

**Arquivo `src/Resma.Web/Catalogo/Ferramenta.cs`**

```csharp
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
```

`Tools` anuncia o formato. Receber uma proposta de chamada ainda não executa a função com este cliente simples. Inspecionamos nome e argumentos e despachamos para o código autorizado. Não instalamos um laço automático de invocação. A resposta final é o dado da loja, com o instante, exibido sem outra rodada.

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
if (args.Contains("medir")) { await Vetorizador.Medir(); return; }
```

**Por**

```csharp
if (args.Contains("saldo"))
{
    var estoque = new Ferramenta(Precos.Lista("Aurora","Ipê",1), DateTimeOffset.UtcNow);
    var posicao = await estoque.Perguntar(app.Services.GetRequiredService<IChatClient>(),
        "Consulte o saldo do código P75-R usando a ferramenta.", default);
    Console.WriteLine(posicao == null ? "Sem chamada válida" : posicao.ToString());
    Console.WriteLine($"Chamadas aceitas: {estoque.Consultas}");
    Console.WriteLine(new Ferramenta(Precos.Lista("Aurora","Ipê",1), DateTimeOffset.UtcNow).Direta("P75-R"));
    return;
}
if (args.Contains("medir")) { await Vetorizador.Medir(); return; }
```

**Arquivo `tests/Resma.Tests/Permissoes.cs`**

```csharp
public class Permissoes
{
    [Fact]
    public void UmaSo()
    {
        var f = new Ferramenta(Precos.Lista("Maré","Sol",1), Precos.Troca);
        Assert.Null(f.Executar("aprovar","P75-R"));
        Assert.Null(f.Executar("saldo","AZ-C"));
        Assert.Equal(0, f.Consultas);
        Assert.Equal(6, f.Executar("saldo","P75-R")?.Saldo);
        Assert.Null(f.Executar("saldo","P75-R"));
        Assert.Equal(1, f.Consultas);
    }
}
```

Com `./m testar` confira o limite. Rode `./m modelo texto` e `./m dotnet run --project src/Resma.Web -- saldo`. Na execução da edição houve uma chamada aceita e as duas consultas devolveram 15 na Aurora. Se a primeira indicar ausência de chamada, examine o suporte do modelo e a proposta de função antes de culpar a tabela. Uma resposta em linguagem natural dizendo “15” não conta como chamada.

**Decida sobre o botão da mesa.** A tela já conhece o código e o contrato. A consulta direta tem menos decisões intermediárias e custo previsível. Vamos mantê-la no atendimento. Uma pergunta livre entre várias operações autorizadas justificaria estudar seleção de ferramentas. Compartilhá-las com outros aplicativos exigiria reaplicar os mesmos limites em cada fronteira. Em nenhum caminho um saldo positivo responde sozinho à pergunta sobre sexta.

[Sumário](Sum%C3%A1rio.md) · [A sexta-feira da escola](25%20-%20A%20sexta-feira%20da%20escola.md)
