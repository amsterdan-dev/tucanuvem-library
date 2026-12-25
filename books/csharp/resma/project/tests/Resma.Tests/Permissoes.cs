using Microsoft.Extensions.AI;

public class Permissoes
{
    [Fact]
    public async Task Proposta()
    {
        var ct = TestContext.Current.CancellationToken;
        var f = new Ferramenta(Precos.Lista("Maré","Sol",1), Precos.Troca);
        var dados = new Dictionary<string,object?> { ["codigo"] = "P75-R" };
        var uma = new FunctionCallContent("1","saldo",dados);
        var extra = new FunctionCallContent("2","saldo",
            new Dictionary<string,object?>(dados) { ["empresa"] = "Aurora" });
        async Task<Posicao?> Tentar(ChatFinishReason fim, params AIContent[] itens)
        {
            using var eco = new Eco("") {
                Preparada = new ChatResponse(new ChatMessage(ChatRole.Assistant, itens.ToList()))
                    { FinishReason = fim }
            };
            return await f.Perguntar(eco, "Saldo?", ct);
        }
        Assert.Null(await Tentar(ChatFinishReason.Stop, new TextContent("6")));
        Assert.Null(await Tentar(ChatFinishReason.Length, uma));
        Assert.Null(await Tentar(ChatFinishReason.ToolCalls, uma, uma));
        Assert.Null(await Tentar(ChatFinishReason.ToolCalls, extra));
        using var fora = new Eco("") { AntesDeResponder = _ => throw new HttpRequestException() };
        Assert.Null(await f.Perguntar(fora, "Saldo?", ct));
        Assert.Equal(0, f.Consultas);
        Assert.Equal(6, (await Tentar(ChatFinishReason.ToolCalls, uma))?.Saldo);
        Assert.Equal(1, f.Consultas);
    }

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
