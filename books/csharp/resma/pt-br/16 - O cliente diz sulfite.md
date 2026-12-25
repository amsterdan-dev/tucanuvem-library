# 16. O cliente diz sulfite

A escola pede “sulfite”. Procure essa sequência de letras no cadastro do capítulo 13. Nenhum produto tem esse nome. A solução mais barata pode caber numa linha de vocabulário da própria distribuidora.

## Duas decisões em ordem

Primeiro determine quem pode entrar na lista. Depois decida a ordem. Um produto proibido não pode vencer por ter o nome perfeito. Marque os códigos que servem para “sulfite 75, avulso” antes de escrever o filtro.

Neste catálogo um código começa com uma letra, tem mais um a sete caracteres alfanuméricos, hífen e uma letra de embalagem. Uma consulta com essa forma só pode devolver o próprio código elegível ou nada. Se alguém pedir P90-R e filtrar 75 g, P75-R não é uma substituição autorizada. O padrão também recusa códigos inexistentes sem indicar se outra empresa os vende. Revise a convenção se mudar de catálogo.

**Arquivo `src/Resma.Web/Catalogo/BuscaTextual.cs`**

```csharp
public static class BuscaTextual
{
    public static bool PareceCodigo(string q) =>
        System.Text.RegularExpressions.Regex.IsMatch(q.Trim(), "^[A-Za-z][A-Za-z0-9]{1,7}-[A-Za-z]$");

    public static Produto[] Elegiveis(string empresa, string comprador, int versao,
        int? gramas, string? unidade) => Precos.Lista(empresa, comprador, versao)
        .Where(x => (gramas == null || x.Gramas == gramas) &&
            (unidade == null || unidade == x.Unidade)).ToArray();

    public static string[] Buscar(Produto[] lista, string q)
    {
        var termo = q.Trim().ToLowerInvariant();
        if (termo == "") return [];
        var exato = lista.SingleOrDefault(x => x.Codigo.Equals(termo, StringComparison.OrdinalIgnoreCase));
        if (exato != null) return [exato.Codigo];
        if (PareceCodigo(q)) return [];
        var palavras = termo.Replace("sulfite", "papel").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return lista.Select(x => new { x.Codigo, pontos = palavras.Count(p =>
                p.Length > 2 && x.Nome.Contains(p, StringComparison.OrdinalIgnoreCase)) })
            .Where(x => x.pontos > 0).OrderByDescending(x => x.pontos)
            .ThenBy(x => x.Codigo, StringComparer.Ordinal).Take(3).Select(x => x.Codigo).ToArray();
    }
}
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
    public static void Mapear(WebApplication app)
    {
```

**Por**

```csharp
    public static void Mapear(WebApplication app)
    {
        app.MapGet("/catalogo", (Sessao s, string comprador, string q, int? gramas, string? unidade) =>
        {
            var lista = BuscaTextual.Elegiveis(s.Empresa, comprador, 1, gramas, unidade);
            return BuscaTextual.Buscar(lista, q);
        });
```

**Arquivo `tests/Resma.Tests/Nomes.cs`**

```csharp
public class Nomes
{
    [Fact]
    public void Apelido()
    {
        var lista = BuscaTextual.Elegiveis("Aurora", "Ipê", 1, 75, "resma");
        Assert.Equal("P75-R", Assert.Single(BuscaTextual.Buscar(lista, "SULFITE")));
        Assert.True(BuscaTextual.PareceCodigo(" p90-r "));
        Assert.True(BuscaTextual.PareceCodigo("AZ-C"));
        Assert.False(BuscaTextual.PareceCodigo("sulfite"));
        Assert.Empty(BuscaTextual.Buscar(lista, "P90-R"));
        Assert.Empty(BuscaTextual.Buscar(lista, "toner"));
    }
}
```

Use `./m testar`. Troque 75 por nulo no teste. A busca por apelido encontra duas opções e `Single` denuncia a ambiguidade. Restaure. Com Clara na mesa, abra [a consulta](http://127.0.0.1:5080/catalogo?comprador=Ip%C3%AA&q=sulfite&gramas=75&unidade=resma). Tire o último filtro. A caixa volta à disputa. Uma consulta por código exato não precisa do modelo.

**Crie uma consulta que fracasse com razão.** “Material para impressora” poderia ser papel ou toner. A busca atual não decide. Se duas marcas couberem, mostre alternativas e peça a preferência. Uma ordem estável por código ajuda a repetir a consulta. Ela não expressa a vontade da escola. Na próxima experiência vamos medir outra noção de semelhança.

[Sumário](Sum%C3%A1rio.md) · [Por que a caneta passou na frente do papel?](17%20-%20Por%20que%20a%20caneta%20passou%20na%20frente%20do%20papel.md)
