using System.Globalization;
using System.Text;

sealed class Sinais
{
    private readonly double[] limites = [0.01, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5];
    private readonly long[] baldes = new long[8];
    private readonly long inicio = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    private readonly object trava = new();
    private long total, erros;
    private double soma;

    public void Observar(double segundos, int status)
    {
        lock (trava)
        {
            total++;
            if (status >= 500) erros++;
            soma += segundos;
            for (int i=0; i<limites.Length; i++)
                if (segundos <= limites[i]) baldes[i]++;
        }
    }

    public string Texto(long conexoes)
    {
        var padrao = CultureInfo.InvariantCulture;
        var s = new StringBuilder();
        lock (trava)
        {
            s.AppendLine("# TYPE patio_http_seconds histogram");
            for (int i=0; i<limites.Length; i++)
                s.AppendLine($"patio_http_seconds_bucket{{le=\"{limites[i].ToString(padrao)}\"}} {baldes[i]}");
            s.AppendLine($"patio_http_seconds_bucket{{le=\"+Inf\"}} {total}");
            s.AppendLine($"patio_http_seconds_count {total}");
            s.AppendLine($"patio_http_seconds_sum {soma.ToString(padrao)}");
            s.AppendLine("# TYPE patio_erros_total counter");
            s.AppendLine($"patio_erros_total {erros}");
        }
        s.AppendLine($"patio_inicio_seconds {inicio}");
        s.AppendLine($"patio_conexoes {conexoes}");
        return s.ToString();
    }
}
