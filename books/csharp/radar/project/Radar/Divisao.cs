static class Divisao
{
    static Resumo EmFatias(int n, int grau)
    {
        var fatias = new Resumo[n];
        var opcoes = new ParallelOptions { MaxDegreeOfParallelism = grau };
        Parallel.For(0, n, opcoes, a =>
        {
            fatias[a] = Pacotes.Contar(n, a, a + 1);
        });

        long testados = 0, cabem = 0, soma = 0;
        foreach (var parte in fatias)
        {
            testados += parte.Testados;
            cabem += parte.Cabem;
            soma += parte.Soma;
        }
        return new(testados, cabem, soma);
    }

    public static int Comparar(int n, int grau)
    {
        var amostra = EmFatias(2, grau);
        if (amostra != new Resumo(8, 7, 37800))
        {
            Console.Error.WriteLine($"Fatia incorreta: {amostra}");
            return 18;
        }
        _ = Pacotes.Contar(64, 0, 64);
        _ = EmFatias(64, grau);
        Console.WriteLine($"n={n} grau={grau} processadores={Environment.ProcessorCount}");

        Resumo Direto() => Relogio.Medir("direto", () => Pacotes.Contar(n, 0, n));
        Resumo Dividido() => Relogio.Medir("fatias", () => EmFatias(n, grau));
        for (int rodada = 1; rodada <= 6; rodada++)
        {
            Console.WriteLine($"rodada={rodada}");
            Resumo direto, dividido;
            if (rodada % 2 == 1)
            {
                direto = Direto();
                dividido = Dividido();
            }
            else
            {
                dividido = Dividido();
                direto = Direto();
            }
            if (direto != dividido || direto.Testados != (long)n * n * n)
            {
                Console.Error.WriteLine($"Divergência: {direto} / {dividido}");
                return 19;
            }
            Console.WriteLine($"iguais {direto}");
        }
        return 0;
    }
}
