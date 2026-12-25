public record Apoio(int? Mensagem, string Campo, string Trecho, int? Inicio, string Papel)
{
    public static Apoio Localizar(int id, string campo, string original, string trecho)
    {
        var i = original.IndexOf(trecho, StringComparison.Ordinal);
        if (trecho.Length == 0 || i < 0 || i != original.LastIndexOf(trecho, StringComparison.Ordinal))
            return new(id, campo, trecho, null, "sem ocorrência única");
        var antes = original[..i].TrimEnd().ToLowerInvariant();
        var papel = antes.EndsWith("com") ? "possível conteúdo" :
            antes.EndsWith("foram") || antes.EndsWith("não quero") ?
            "referência ou recusa" : "revisar no contexto";
        return new(id, campo, trecho, i, papel);
    }
}
