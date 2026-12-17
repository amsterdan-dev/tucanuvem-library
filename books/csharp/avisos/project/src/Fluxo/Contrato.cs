using System.Text.Json;

namespace Fluxo;

public static class Contrato
{
    private static readonly JsonSerializerOptions Opcoes = new() { AllowDuplicateProperties = false };

    public static Aviso Ler(string corpo)
    {
        var evento = JsonSerializer.Deserialize<Evento>(corpo, Opcoes);
        if (evento is not { Versao: 1, Aviso: { } a } ||
            a.Id == Guid.Empty || string.IsNullOrWhiteSpace(a.Texto))
            throw new JsonException("Evento incompatível.");
        return a;
    }
}

public sealed class Triagem(Fila fila)
{
    public async Task<string> Reprocessar(Guid esperado, CancellationToken ct)
    {
        var item = await fila.Obter(fila.Erros, ct);
        if (item is null) return "vazio";
        var aviso = Contrato.Ler(item.Corpo);
        if (aviso.Id != esperado || !aviso.ComChave) throw new InvalidOperationException("Revisar lote.");
        await fila.Publicar(fila.Nome, item.Corpo, ct);
        await fila.Confirmar(item, ct);
        return "reposto";
    }
}
