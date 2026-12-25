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
