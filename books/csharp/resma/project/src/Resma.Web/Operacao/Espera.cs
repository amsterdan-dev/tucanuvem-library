using System.Text.Json;
public static class Espera
{
    public static async Task<IResult> Tentar(Func<CancellationToken,Task<IResult>> trabalho,
        CancellationToken pedido, int ms = 20000)
    {
        using var tempo = CancellationTokenSource.CreateLinkedTokenSource(pedido);
        tempo.CancelAfter(ms);
        try { return await trabalho(tempo.Token); }
        catch (OperationCanceledException) when (!pedido.IsCancellationRequested)
        { return Falha("tempo"); }
        catch (HttpRequestException) { return Falha("indisponivel"); }
        catch (JsonException) { return Falha("formato"); }
    }
    static IResult Falha(string motivo) =>
        Results.Json(new { motivo, acao = "Continue à mão." }, statusCode: 503);
}
