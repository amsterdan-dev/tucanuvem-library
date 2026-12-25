using Microsoft.Extensions.AI;
using System.Text.Json;

public class LeitorDeMensagem(IChatClient chat)
{
    public const string Direto = """
        Extraia a solicitação final do cliente sobre papel A4.
        Quantidade é o número de embalagens pedidas, ou null se não informado.
        Unidade deve ser "caixa", "resma" ou "incerta" se omitida.
        Gramatura é o peso do papel em g/m² (75 ou 90), ou null se omitido.
        Responda só com o objeto JSON. Não adivinhe dados.
        """;

    public async Task<Sugestao> Extrair(string texto, CancellationToken ct, string instrucao = Direto)
    {
        if (texto.Length is < 1 or > 4000) return new(null, "tamanho");
        var opcoes = new ChatOptions {
            Temperature = 0, MaxOutputTokens = 120, Seed = 42,
            Reasoning = new() { Effort = ReasoningEffort.None }
        };
        try
        {
            var r = await chat.GetResponseAsync<Leitura>(
                new ChatMessage[] { new(ChatRole.System, instrucao), new(ChatRole.User, texto) },
                options: opcoes, useJsonSchemaResponseFormat: true, cancellationToken: ct);
            if (r.FinishReason != ChatFinishReason.Stop) return new(null, "incompleta");
            return Sugestao.Conferir(r.TryGetResult(out var v) ? v : null);
        }
        catch (JsonException) { return new(null, "ilegível"); }
    }

    public async Task<string> Ler(string texto, CancellationToken ct)
    {
        var sugestao = await Extrair(texto, ct);
        return sugestao is { Estado: "conferir", Valor: { } valor }
            ? "Confira o pedido. " + valor.ParaConferir()
            : "Leitura sem confirmação. Confira a mensagem e preencha os campos.";
    }
}
