static partial class Acervo
{
    static string Chave(string valor) => string.Concat(valor.Normalize(NormalizationForm.FormD)
        .Where(c => char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)).ToLowerInvariant();

    public static Task Aula01(bool erro, string[] args)
    {
        string[] fichas = ["Praça das Artes", "Mercado de Flores"];
        string Texto(string s) => erro ? s : Chave(s);
        var achados = fichas.Where(f => Texto(f).Contains(Texto("praca"))).ToArray();
        Console.WriteLine($"achados={achados.Length}");
        Exigir(achados.SequenceEqual([fichas[0]]), "localizar só a praça");
        return Task.CompletedTask;
    }
}
