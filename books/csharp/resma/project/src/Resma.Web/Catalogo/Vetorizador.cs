using Microsoft.Extensions.AI;
using OllamaSharp;

public static class Vetorizador
{
    public const string Modelo = "qwen3-embedding:0.6b";
    public static double Distancia(float[] a, float[] b)
    {
        if (a.Length != b.Length) throw new ArgumentException("Dimensões");
        double ab = 0, aa = 0, bb = 0;
        for (int i = 0; i < a.Length; i++)
        {
            ab += a[i]*b[i];
            aa += a[i]*a[i];
            bb += b[i]*b[i];
        }
        if (aa == 0 || bb == 0) throw new ArgumentException("Vetor nulo");
        return 1 - ab / Math.Sqrt(aa * bb);
    }

    public static async Task<float[][]> Gerar(string[] textos, CancellationToken ct)
    {
        using IEmbeddingGenerator<string, Embedding<float>> g =
            new OllamaApiClient(new Uri("http://modelo:11434"), Modelo);
        var lote = await g.GenerateAsync(textos, cancellationToken: ct);
        return lote.Select(e => e.Vector.ToArray()).ToArray();
    }

    public static async Task Medir()
    {
        string[] textos = ["Resma de papel A4 75 g", "Caixa de papel A4 75 g",
            "Resma de papel A4 90 g", "Caneta azul", "sulfite para impressora"];
        var v = await Gerar(textos, default);
        Console.WriteLine($"Dimensão {v[0].Length}");
        foreach (var i in Enumerable.Range(0, 4).OrderBy(i => Distancia(v[i], v[4])))
            Console.WriteLine($"{textos[i]} {Distancia(v[i], v[4]):F4}");
    }
}
