# 17. Por que a caneta passou na frente do papel?

Desenhe setas de (0,0) até (1,0), (2,0) e (0,1). Qual das duas últimas segue a direção da primeira? Vamos transformar esse desenho numa conta que também funciona quando já não conseguimos desenhar os eixos.

## A conta com duas coordenadas

Multiplique as posições correspondentes e some. Para (1,0) e (2,0) dá 2. Divida pelo produto dos comprimentos, 1 × 2. O cosseno dá 1. Para (0,1) o numerador dá 0. Ao subtrair de 1, a direção idêntica tem **distância zero** e a perpendicular tem distância 1. Um vetor nulo não tem direção.

Um modelo de embeddings produz uma sequência de números a partir de um texto. Trechos parecidos podem apontar em direções próximas. O sentido de cada coordenada depende do gerador. Não há um eixo chamado “quer comprar”.

**Arquivo `src/Resma.Web/Catalogo/Vetorizador.cs`**

```csharp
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
```

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
if (args.Contains("contas"))
```

**Por**

```csharp
if (args.Contains("medir")) { await Vetorizador.Medir(); return; }
if (args.Contains("contas"))
```

**Arquivo `tests/Resma.Tests/Setas.cs`**

```csharp
public class Setas
{
    [Fact]
    public void Direcao()
    {
        Assert.Equal(0, Vetorizador.Distancia([1,0], [2,0]));
        Assert.Equal(1, Vetorizador.Distancia([1,0], [0,1]));
        Assert.Throws<ArgumentException>(() => Vetorizador.Distancia([0,0], [0,1]));
    }
}
```

Rode `./m testar` e faça `docker compose --profile ia up -d --wait modelo` seguido de `docker compose run --rm -T obter pull qwen3-embedding:0.6b`. Estamos baixando outro modelo. Consulte a [ficha do gerador](https://ollama.com/library/qwen3-embedding:0.6b). O volume guarda os dois. A configuração permite só um carregado de cada vez.

**Em `m`, substitua**

```bash
    [[ "$1" == texto ]] || exit 2
    dc --profile ia up -d --wait modelo
    dc run --rm -T obter pull qwen3:0.6b
```

**Por**

```bash
    case "$1" in
      texto) nome=qwen3:0.6b ;;
      vetores) nome=qwen3-embedding:0.6b ;;
      *) exit 2 ;;
    esac
    dc --profile ia up -d --wait modelo
    dc run --rm -T obter pull "$nome"
```

Execute `./m modelo vetores` e `./m dotnet run --project src/Resma.Web -- medir`. Registre modelo, identificador, dimensão e ordem. Obtivemos 1.024 coordenadas. A caneta veio primeiro (0,4025), seguida pela resma de 75 (0,4146), a de 90 (0,4187) e a caixa (0,4337). Se a dimensão mudar, interrompa a montagem da coluna seguinte e confira a versão. Inverta temporariamente para `OrderByDescending`. Até um bom modelo passaria a recomendar os mais distantes. Restaure.

**Explique uma caneta perto do papel.** Os dois aparecem em material de escritório. A proximidade de uso pode ajudar uma busca ampla e atrapalhar uma compra precisa. Se o papel de 90 g perder para uma caneta, isso não mede a probabilidade de a escola querer escrever. Compare com as restrições do capítulo anterior.

[Sumário](Sum%C3%A1rio.md) · [A vaga roubada na lista de três](18%20-%20A%20vaga%20roubada%20na%20lista%20de%20tr%C3%AAs.md)
