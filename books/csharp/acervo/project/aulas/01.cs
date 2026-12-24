static partial class Acervo
{
    static string Chave(string valor) => string.Concat(valor.Normalize(NormalizationForm.FormD)
        .Where(c => char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)).ToLowerInvariant();

    public static Task Aula01(bool erro, string[] args)
    {
        string[] fichas = ["Praça das Artes", "Mercado de Flores"];
        string Texto(string s) => erro ? s.ToLowerInvariant() : Chave(s);
        var achados = fichas.Where(f => Texto(f).Contains(Texto("praca"))).ToArray();
        Console.WriteLine($"achados={achados.Length}");
        if (erro && achados.Length != 0) throw new Exception("controle da cedilha");
        foreach (var titulo in achados) Console.WriteLine(titulo);
        Exigir(achados.SequenceEqual(["Praça das Artes"]), "localizar só a praça");
        return Task.CompletedTask;
    }
}
