static partial class Esteira
{
    static Oferta Ler(ReadOnlySpan<char> texto)
    {
        int a = texto.IndexOf(';');
        int b = texto.LastIndexOf(';');
        if (a <= 0 || b <= a + 1) throw new FormatException("campos incompletos");
        return new(int.Parse(texto[..a]), int.Parse(texto[(a + 1)..b]),
                   int.Parse(texto[(b + 1)..]));
    }

    public static Task Aula03(bool erro, string[] args)
    {
        string linha = "37;349;7";
        if (Ler(linha) != Separar(linha)) throw new Exception("semântica");
        const int vezes = 100_000;
        long soma = 0;
        long inicio = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < vezes; i++)
            soma += (erro ? Separar(linha) : Ler(linha)).Centavos;
        long bytes = GC.GetAllocatedBytesForCurrentThread() - inicio;
        Console.WriteLine($"centavos={soma} bytes/linha={(double)bytes / vezes:F2}");
        if (soma != 34_900_000) throw new Exception("total");
        Exigir(bytes < vezes * 8L, "alocação por linha");
        return Task.CompletedTask;
    }
}
