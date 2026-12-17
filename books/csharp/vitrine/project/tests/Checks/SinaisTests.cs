using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class SinaisTests
{
    private sealed class Erro : IBusca
    {
        public Task<Item[]> Ler(int loja, CancellationToken ct) => throw new IOException();
    }

    [Theory]
    [InlineData("ok")]
    [InlineData("erro")]
    [InlineData("cancelada")]
    public async Task MedeMesmoNaFalha(string esperado)
    {
        using var sinais = new Sinais(NullLogger<Sinais>.Instance);
        using var metricas = new MeterListener();
        var pontos = new List<string>();
        metricas.InstrumentPublished = (i, m) =>
        {
            if (i.Meter == sinais.Medidor && i.Name == "busca.ms") m.EnableMeasurementEvents(i);
        };
        metricas.SetMeasurementEventCallback<double>((_, ms, tags, _) =>
        {
            Assert.True(ms >= 0);
            Assert.Equal(2, tags.Length);
            foreach (var t in tags)
                if (t.Key == "resultado") pontos.Add((string)t.Value!);
        });
        metricas.Start();
        var spans = new List<Activity>();
        using var ouvinte = new ActivityListener
        {
            ShouldListenTo = fonte => fonte == sinais.Fonte,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = spans.Add
        };
        ActivitySource.AddActivityListener(ouvinte);
        using var fim = new CancellationTokenSource();
        if (esperado == "cancelada") fim.Cancel();
        IBusca fonte = esperado == "erro" ? new Erro() : new Amostra();
        var falha = await Record.ExceptionAsync(() => sinais.Medir(fonte, 2, fim.Token));
        Assert.Equal(esperado == "ok", falha is null);
        Assert.Equal(esperado, Assert.Single(pontos));
        Assert.Equal(esperado, Assert.Single(spans).GetTagItem("resultado"));
    }
}
