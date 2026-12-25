# 4. A regra que escolheu a compra errada

Passe uma régua sobre “Na semana passada foram 9 caixas. Hoje quero 3 resmas de A4 75g.” Pare no primeiro par de número e embalagem. Um programa que pare com você venderá R$ 2.700 em lugar de R$ 90. Um objeto perfeitamente preenchido consegue representar o pedido errado.

## Duas leituras da mesma frase

Vamos guardar a saída crua antes de qualquer correção. Na primeira versão, `\b` procura fronteira de palavra, `[0-9]{1,9}` limita o número que cabe na conversão e `\s+` pede espaços. O grupo entre parênteses captura o valor. `(?:...)` organiza alternativas sem criar outro grupo. Cubra a segunda função e acompanhe cada busca com a ponta do lápis.

**Arquivo `src/Resma.Web/Leitura/PorRegras.cs`**

```csharp
using System.Text.RegularExpressions;
public record Leitura(int? Quantidade, string Unidade, int? Gramatura)
{
    public string ParaConferir() =>
        $"Quantidade · {Quantidade?.ToString() ?? "a confirmar"} · Unidade · {Unidade} · " +
        $"Gramatura · {(Gramatura is int g ? $"{g} g/m²" : "a confirmar")}";
}
public static class PorRegras
{
    public static Leitura Regra(string texto)
    {
        var unidade = Regex.Match(texto.ToLowerInvariant(), @"\b(caixas?|cx|resmas?)\b").Value;
        var qtd = Regex.Match(texto.ToLowerInvariant(), @"\b([0-9]{1,9})\s+(?:de|caixas?|cx|resmas?)\b");
        var g = Regex.Match(texto.ToLowerInvariant(), @"\b(75|90)\s*g");
        return new(qtd.Success ? int.Parse(qtd.Groups[1].Value) : null,
            unidade.StartsWith('c') ? "caixa" : unidade.StartsWith('r') ? "resma" : "incerta",
            g.Success ? int.Parse(g.Groups[1].Value) : null);
    }
    public static Leitura ComDicionario(string texto)
    {
        Dictionary<string,int> numeros = new()
        {
            ["um"]=1, ["uma"]=1, ["dois"]=2, ["duas"]=2, ["três"]=3, ["tres"]=3,
            ["quatro"]=4, ["cinco"]=5, ["seis"]=6, ["sete"]=7, ["oito"]=8, ["nove"]=9,
            ["dez"]=10, ["onze"]=11, ["doze"]=12, ["meia dúzia"]=6, ["uma dúzia"]=12
        };
        var s = texto.ToLowerInvariant();
        s = Regex.Replace(s, @"\b(meia dúzia|uma dúzia|\w+)\b",
            m => numeros.TryGetValue(m.Value, out var n) ? n.ToString() : m.Value);
        var opcoes = Regex.Matches(s, @"\b([0-9]{1,9})\s+(?:de\s+)?(caixas?|cx|resmas?)\b");
        var inicial = Regra(s);
        if (opcoes.Count < 2) return inicial;
        var ultima = opcoes[^1];
        if (!Regex.IsMatch(s[..ultima.Index], @"\b(corrig\w*|correção|não quero|na verdade|em vez de)\b"))
            return inicial;
        return inicial with {
            Quantidade = int.Parse(ultima.Groups[1].Value),
            Unidade = ultima.Groups[2].Value.StartsWith('r') ? "resma" : "caixa"
        };
    }
}
```

A segunda versão traduz “meia dúzia” antes de tratar palavras isoladas. Tente inverter essa ordem e veja o que sobra da expressão. `opcoes[^1]` seleciona o último par. A regra o prefere quando detecta uma expressão de correção antes dele. Ela tem uma hipótese linguística que podemos derrubar.

Clara precisa distinguir “não sei” de zero. O método `ParaConferir` põe um nome ao lado de cada medida e deixa a ausência explícita. Compare a frase “papel A4 75g” com “0 resmas de A4 75g”. Só a primeira deve pedir a quantidade ausente. O zero existe no texto, mas a venda o rejeita. A apresentação preserva essa diferença.

**Em `src/Resma.Web/Pages/Mesa.cshtml`, substitua**

```cshtml
<p role="status">@Model.Aviso</p>
```

**Por**

```cshtml
<p role="status">@Model.Aviso</p>
@if (Model.Texto is { Length: > 0 and <= 4000 } texto)
{
    <p>Primeira leitura · @PorRegras.Regra(texto).ParaConferir()</p>
    <p>Com dicionário · @PorRegras.ComDicionario(texto).ParaConferir()</p>
}
```

**Arquivo `tests/Resma.Tests/Palavras.cs`**

```csharp
public class Palavras
{
    [Fact]
    public void LeituraBruta()
    {
        Assert.Equal(new Leitura(2, "caixa", 75),
            PorRegras.Regra("Preciso de 2 caixas de papel A4 75 g."));
        Assert.Equal(6, PorRegras.ComDicionario("meia dúzia de resmas").Quantidade);
        var texto = "Na semana passada foram 9 caixas. Hoje quero 3 resmas de A4 75g.";
        Assert.Equal(new Leitura(9, "caixa", 75), PorRegras.Regra(texto));
    }
}
```

Execute `./m testar` e `./m web`. Na mesa, digite a frase inicial e preencha 3, resma e 75. Compare as sugestões com o total. A última asserção registra o erro exato da versão antiga. Verificar apenas que a resposta difere de três resmas também aceitaria uma proposta vazia. Se você melhorar a regra a ponto de ela falhar, confira qual valor passou a sair e então substitua a caracterização por uma exigência de acerto.

**Troque a posição da correção.** “Pode cotar 4 resmas de A4 90g em vez de 4 caixas?” Qual das duas leituras usar? Teste no formulário antes de ler a solução. O cálculo ainda só tem tabela para 75.

**Conferência.** A primeira acerta. A segunda troca a unidade porque “em vez de” apresenta a alternativa descartada. Sempre escolher a última também perderia. A apresentação lado a lado conserva a decisão nas mãos de Clara. Agora podemos perguntar quanto um modelo consegue melhorar esse resultado.

[Sumário](Sum%C3%A1rio.md) · [Uma resposta que veio de outro processo](05%20-%20Uma%20resposta%20que%20veio%20de%20outro%20processo.md)
