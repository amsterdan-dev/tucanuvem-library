using System.Diagnostics;
using System.Diagnostics.Metrics;

public sealed class Sinais : IDisposable
{
    public ActivitySource Fonte { get; } = new("Vitrine");
    public Meter Medidor { get; } = new("Vitrine");
    private readonly Histogram<double> duracao;
    private readonly ILogger<Sinais> log;

    public Sinais(ILogger<Sinais> log)
    {
        this.log = log;
        duracao = Medidor.CreateHistogram<double>("busca.ms", "ms");
    }

    public async Task<Item[]> Medir(IBusca busca, int loja, CancellationToken ct)
    {
        var inicio = Stopwatch.GetTimestamp();
        using var atividade = Fonte.StartActivity("catalogo.buscar");
        atividade?.SetTag("loja", loja);
        var resultado = "erro";
        try
        {
            var itens = await busca.Ler(loja, ct);
            resultado = "ok";
            return itens;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            resultado = "cancelada";
            throw;
        }
        catch (Exception erro)
        {
            atividade?.SetStatus(ActivityStatusCode.Error);
            atividade?.SetTag("error.type", erro.GetType().FullName);
            throw;
        }
        finally
        {
            var ms = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
            atividade?.SetTag("resultado", resultado);
            duracao.Record(ms,
                new("loja", loja), new("resultado", resultado));
            log.LogInformation("Busca {Loja} {Resultado} {Ms} ms {TraceId}",
                loja, resultado, ms, Activity.Current?.TraceId);
        }
    }

    public static async Task<T> Etapa<T>(Sinais? sinais, string nome, CancellationToken ct,
        Func<Task<T>> executar, int? posicoes = null)
    {
        using var etapa = sinais?.Fonte.StartActivity(nome);
        if (posicoes.HasValue) etapa?.SetTag("posicoes", posicoes.Value);
        try
        {
            return await executar();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception erro)
        {
            etapa?.SetStatus(ActivityStatusCode.Error);
            etapa?.SetTag("error.type", erro.GetType().FullName);
            throw;
        }
    }

    public void Dispose()
    {
        Medidor.Dispose();
        Fonte.Dispose();
    }
}
