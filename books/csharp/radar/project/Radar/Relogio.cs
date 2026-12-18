using System.Diagnostics;

static class Relogio
{
    public static T Medir<T>(string nome, Func<T> acao)
    {
        using var processo = Process.GetCurrentProcess();
        var antes = processo.TotalProcessorTime;
        var inicio = Stopwatch.GetTimestamp();
        T valor = acao();
        var parede = Stopwatch.GetElapsedTime(inicio);
        var cpu = processo.TotalProcessorTime - antes;
        Console.WriteLine($"{nome} parede={parede.TotalMilliseconds:F1} ms " +
            $"cpu={cpu.TotalMilliseconds:F1} ms");
        return valor;
    }
}
