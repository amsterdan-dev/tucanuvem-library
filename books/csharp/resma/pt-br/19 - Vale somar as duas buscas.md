# 19. Vale somar as duas buscas?

A busca por palavras conta coincidências. A vetorial devolve distância, em que menor é melhor. Se somarmos as medidas, uma distância pior pode virar prêmio. Antes de escolher uma fórmula, escreva uma ficha de avaliação.

| Consulta | Primeiro produto aceitável | Tratamento |
| --- | --- | --- |
| P75-C | P75-C | Conservar o código |
| sulfite para impressora | P75-R ou P75-C na oferta de 75 g | Comparar posições |
| escrita azul | AZ-C | Verificar o sinônimo |
| toner compatível | nenhum | Medir sugestões indevidas em separado |

## Um voto por posição

Se um item aparece em primeiro, ganha 1/11. Em segundo, 1/12. Ausência vale zero. O 10 do denominador é uma escolha da experiência. Com ele, duas boas posições podem superar um primeiro lugar isolado. A fusão por postos recíprocos evita interpretar as unidades internas de cada busca.

**Arquivo `src/Resma.Web/Catalogo/Comparar.cs`**

```csharp
public static class Comparar
{
    public static string[] Juntar(string[] a, string[] b)
    {
        static double Voto(string[] lista, string item)
        {
            int i = Array.IndexOf(lista, item);
            return i < 0 ? 0 : 1d / (11 + i);
        }
        return a.Union(b).OrderByDescending(x => Voto(a,x) + Voto(b,x))
            .ThenBy(x => x, StringComparer.Ordinal).Take(3).ToArray();
    }

    public static double Reciproca(string[] resposta, params string[] aceitos)
    {
        int i = Array.FindIndex(resposta, x => aceitos.Contains(x));
        return i < 0 ? 0 : 1d / (i + 1);
    }
}
```

**Arquivo `tests/Resma.Tests/Postos.cs`**

```csharp
public class Postos
{
    [Fact]
    public void UmaListaPodeResgatarOutra()
    {
        string[] a = ["P75-C","P75-R"];
        string[] b = ["AZ-C","P75-R","P90-R"];
        var ambas = Comparar.Juntar(a,b);
        Assert.Equal("P75-R", ambas[0]);
        Assert.Equal(0.5, Comparar.Reciproca(b,"P75-R"));
        Assert.Equal(1, Comparar.Reciproca(ambas,"P75-R"));
        Assert.Equal(0, Comparar.Reciproca(ambas,"TONER"));
    }
}
```

Rode `./m testar`. Faça as somas no papel. P75-R recebe 2/12 e o primeiro isolado recebe 1/11. Agora troque a resposta aceita para AZ-C. A fusão empurra para baixo o item que estava em primeiro. Uma lista mais democrática pode piorar uma consulta.

**Construa o placar.** Para cada consulta positiva, marque 1 se algum dos três serve e 0 caso contrário. A média é a taxa de acerto entre os três primeiros. Ao usar `Reciproca`, a média também premia chegar cedo. Com posições 1, 2 e nenhuma, obtemos 2/3 na primeira medida e (1 + 0,5 + 0)/3 na segunda.

**O caso negativo.** Forçar três vizinhos quase sempre produz candidatos até para toner. Meça separadamente quantas vezes a lista deveria estar vazia e não esteve. Por enquanto deixe a combinação como escolha explícita. No próximo capítulo vamos registrar o tempo de cada chamada pela aba Rede do navegador e comparar com esse ganho.

[Sumário](Sum%C3%A1rio.md) · [Trocar o modelo sem misturar os vetores](20%20-%20Trocar%20o%20modelo%20sem%20misturar%20os%20vetores.md)
