using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Fluxo;

public sealed class Sinais : IDisposable
{
    public Meter Medidor { get; } = new("Avisos");
    public ActivitySource Fonte { get; } = new("Avisos");
    private readonly Counter<long> entregas;

    public Sinais() => entregas = Medidor.CreateCounter<long>("avisos.entregas");

    public void Registrar(string resultado) =>
        entregas.Add(1, new KeyValuePair<string, object?>("resultado", resultado));

    public void Dispose()
    {
        Medidor.Dispose();
        Fonte.Dispose();
    }
}

public sealed class Ciclo(Publicador publicar, Consumidor consumir, Sinais sinais)
{
    public async Task<string> Executar(CancellationToken ct)
    {
        using var atividade = sinais.Fonte.StartActivity("avisos.ciclo");
        var saiu = await publicar.Passo(ct);
        var resultado = await consumir.Passo(ct);
        atividade?.SetTag("publicou", saiu);
        atividade?.SetTag("resultado", resultado);
        if (resultado != "vazio") sinais.Registrar(resultado);
        return resultado;
    }
}

public sealed class Turno(Banco banco, Transporte transporte, Sinais sinais, ILogger<Turno> log)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var fila = await Fila.Conectar("avisos", stoppingToken);
        var ciclo = new Ciclo(new Publicador(banco, fila), new Consumidor(banco, fila, transporte), sinais);
        while (!stoppingToken.IsCancellationRequested)
        {
            var resultado = await ciclo.Executar(stoppingToken);
            if (resultado == "vazio") await Task.Delay(250, stoppingToken);
            else log.LogInformation("Entrega {Resultado}", resultado);
        }
    }
}
