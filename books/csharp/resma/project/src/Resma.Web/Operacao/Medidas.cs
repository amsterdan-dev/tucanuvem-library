using System.Diagnostics;
using System.Diagnostics.Metrics;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

public static class Medidas
{
    static readonly ActivitySource Fonte = new("Resma");
    static readonly Meter Medidor = new("Resma");
    static readonly Histogram<double> Tempo = Medidor.CreateHistogram<double>("resma.duracao","ms");
    public static readonly Counter<long> Tokens = Medidor.CreateCounter<long>("resma.tokens");

    static readonly Counter<long> Recusas = Medidor.CreateCounter<long>("resma.recusas");

    public static IResult Recusar(string motivo, IResult resposta)
    {
        Recusas.Add(1, new KeyValuePair<string,object?>("motivo", motivo));
        return resposta;
    }

    public static void Configurar(WebApplicationBuilder b)
    {
        b.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
        b.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
        if (b.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] == null) return;
        b.Services.AddOpenTelemetry()
            .WithTracing(t => t.AddSource("Resma").AddOtlpExporter())
            .WithMetrics(m => m.AddMeter("Resma").AddOtlpExporter());
    }

    public static async Task<T> Medir<T>(string etapa, Func<Task<T>> executar)
    {
        using var atividade = Fonte.StartActivity(etapa);
        var inicio = Stopwatch.GetTimestamp();
        try { return await executar(); }
        finally { Tempo.Record(Stopwatch.GetElapsedTime(inicio).TotalMilliseconds,
            new KeyValuePair<string,object?>("etapa", etapa)); }
    }
}
