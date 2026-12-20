public sealed class Rastreio() : Etapa(31, "ligada", "solta")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        using var fonte = new ActivitySource("Doca.Fatura");
        using var escuta = new ActivityListener
        {
            ShouldListenTo = s => s == fonte,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(escuta);
        using var pai = fonte.StartActivity("turno")!;
        var elo = pai.Id;
        pai.Stop();
        ActivityContext.TryParse(risco ? null : elo,null,out var recebido);
        using var filho = fonte.StartActivity("emitir",ActivityKind.Consumer,recebido)!;
        return Task.FromResult(filho.TraceId == pai.TraceId && filho.ParentSpanId == pai.SpanId
            ? "ligada" : "solta");
    }
}
