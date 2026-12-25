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
