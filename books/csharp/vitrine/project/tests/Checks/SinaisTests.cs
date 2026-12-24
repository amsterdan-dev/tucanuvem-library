using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class SinaisTests
{
    private sealed class Erro(Exception defeito) : IBusca
    {
        public Task<Item[]> Ler(int loja, CancellationToken ct) => throw defeito;
    }

    [Theory]
    [InlineData("ok")]
    [InlineData("erro")]
    [InlineData("cancelada")]
    public async Task MedeMesmoNaFalha(string esperado)
    {
        await Conferir(esperado, esperado == "erro" ? new IOException() : null);
        if (esperado == "ok") await Conferir(esperado, null, 1);
        if (esperado == "erro")
            await Conferir(esperado, new OperationCanceledException());
    }

    private static async Task Conferir(string esperado, Exception? defeito, int loja = 2)
    {
        using var sinais = new Sinais(NullLogger<Sinais>.Instance);
        using var metricas = new MeterListener();
        var pontos = new List<string>();
        var lojas = new List<int>();
        metricas.InstrumentPublished = (i, m) =>
        {
            if (i.Meter == sinais.Medidor && i.Name == "busca.ms") m.EnableMeasurementEvents(i);
        };
        metricas.SetMeasurementEventCallback<double>((_, ms, tags, _) =>
        {
            Assert.True(ms >= 0);
            Assert.Equal(2, tags.Length);
            foreach (var t in tags)
            {
                if (t.Key == "resultado") pontos.Add((string)t.Value!);
                if (t.Key == "loja") lojas.Add(Assert.IsType<int>(t.Value));
            }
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
        IBusca fonte = defeito is not null ? new Erro(defeito) : new Amostra();
        var falha = await Record.ExceptionAsync(() => sinais.Medir(fonte, loja, fim.Token));
        Assert.Equal(esperado == "ok", falha is null);
        Assert.Equal(esperado, Assert.Single(pontos));
        Assert.Equal(loja, Assert.Single(lojas));
        var span = Assert.Single(spans);
        Assert.Equal(loja, span.GetTagItem("loja"));
        Assert.Equal(esperado, span.GetTagItem("resultado"));
        if (esperado == "erro")
        {
            Assert.Same(defeito, falha);
            Assert.Equal(ActivityStatusCode.Error, span.Status);
            Assert.Equal(defeito!.GetType().FullName, span.GetTagItem("error.type"));
            Assert.Null(span.StatusDescription);
        }
        else
        {
            Assert.Equal(ActivityStatusCode.Unset, span.Status);
            Assert.Null(span.GetTagItem("error.type"));
            if (esperado == "cancelada") Assert.IsAssignableFrom<OperationCanceledException>(falha);
        }
    }
}
