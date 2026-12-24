using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

static partial class Viagem
{
    sealed class Entrega(Action recebido) : DelegatingHandler(new HttpClientHandler())
    {
        protected override HttpResponseMessage Send(HttpRequestMessage req, CancellationToken ct)
        {
            var r = base.Send(req, ct);
            if (r.IsSuccessStatusCode) recebido();
            return r;
        }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            var r = await base.SendAsync(req, ct);
            if (r.IsSuccessStatusCode) recebido();
            return r;
        }
    }

    public static Task Aula14(bool erro, string[] args)
    {
        int aceitas = 0;
        using var fonte = new ActivitySource("Viagem.Agencia");
        using var provedor = Sdk.CreateTracerProviderBuilder()
            .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("agencia"))
            .AddSource(fonte.Name)
            .AddOtlpExporter(op =>
            {
                op.Endpoint = new Uri("http://painel:18890/v1/traces");
                op.Protocol = OtlpExportProtocol.HttpProtobuf;
                op.HttpClientFactory = () => new HttpClient(new Entrega(() => Interlocked.Increment(ref aceitas)));
            }).Build();
        bool ligado;
        ActivityTraceId rastro;
        using (var raiz = fonte.StartActivity("montar pacote")!)
        {
            rastro = raiz.TraceId;
            var pai = erro ? new ActivityContext(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(),
                ActivityTraceFlags.Recorded) : raiz.Context;
            using var reserva = fonte.StartActivity("consultar quarto", ActivityKind.Client, pai)!;
            Console.WriteLine($"raiz={raiz.SpanId} consulta={reserva.TraceId} pai={reserva.ParentSpanId}");
            ligado = reserva.TraceId == raiz.TraceId && reserva.ParentSpanId == raiz.SpanId;
        }
        if (!provedor.ForceFlush(15000) || aceitas == 0) throw new Exception("sem resposta OTLP");
        Console.WriteLine($"rastro={rastro} respostas OTLP com sucesso={aceitas} relação válida={ligado}");
        Exigir(ligado, "rastro partido");
        return Task.CompletedTask;
    }
}
