readonly record struct Resumo(long Testados, long Cabem, long Soma);

static class Pacotes
{
    static int Preco(int i) => 1500 + i * 700 % 2001;

    public static Resumo Contar(int n, int inicio, int fim)
    {
        long testados = 0, cabem = 0, soma = 0;
        for (int a = inicio; a < fim; a++)
        for (int b = 0; b < n; b++)
        {
            int parcial = Preco(a) + Preco(b);
            for (int c = 0; c < n; c++)
            {
                int preco = parcial + Preco(c);
                testados++;
                if (preco <= 5900)
                {
                    cabem++;
                    soma += preco;
                }
            }
        }
        return new(testados, cabem, soma);
    }

    public static int Conferir(int n)
    {
        var pequeno = Contar(2, 0, 2);
        if (pequeno != new Resumo(8, 7, 37800))
        {
            Console.Error.WriteLine($"Falha na amostra: {pequeno}");
            return 11;
        }

        _ = Contar(64, 0, 64);
        Relogio.Medir("pausa", () => { Thread.Sleep(250); return 0; });
        var lote = Relogio.Medir("calculo", () => Contar(n, 0, n));
        Console.WriteLine(lote);
        return lote.Testados == (long)n * n * n ? 0 : 12;
    }
}
