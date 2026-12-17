using System.Diagnostics;
using System.Diagnostics.Metrics;
using Fluxo;
using Xunit;

public class SinaisTests
{
    [Theory]
    [InlineData("enviado")]
    [InlineData("incerto")]
    [InlineData("separado")]
    public void MedePorResultado(string resultado)
    {
        using var sinais = new Sinais();
        using var ouvinte = new MeterListener();
        var pontos = new List<(long, string)>();
        ouvinte.InstrumentPublished = (instrumento, receptor) =>
        {
            if (instrumento.Meter == sinais.Medidor && instrumento.Name == "avisos.entregas")
                receptor.EnableMeasurementEvents(instrumento);
        };
        ouvinte.SetMeasurementEventCallback<long>((_, valor, tags, _) =>
        {
            foreach (var tag in tags)
                pontos.Add((valor, $"{tag.Key}={tag.Value}"));
        });
        ouvinte.Start();
        sinais.Registrar(resultado);
        Assert.Equal((1L, $"resultado={resultado}"), Assert.Single(pontos));
    }

    [Fact]
    public async Task EncerraAtividadeComResultado()
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var parceiro = new Parceiro();
        await using var mq = await Corretor.Criar(ct);
        using var sinais = new Sinais();
        var estados = new List<string>();
        using var ouvinte = new ActivityListener
        {
            ShouldListenTo = fonte => fonte == sinais.Fonte,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = a => estados.Add(a.GetTagItem("resultado")?.ToString() ?? "-")
        };
        ActivitySource.AddActivityListener(ouvinte);
        var ciclo = new Ciclo(new Publicador(lab.Banco, mq.Fila),
            new Consumidor(lab.Banco, mq.Fila, parceiro.Transporte), sinais);
        lab.Banco.Registrar(lab.Novo());
        await ciclo.Executar(ct);
        await ciclo.Executar(ct);
        Assert.Equal(new[] { "enviado", "vazio" }, estados);
    }
}
