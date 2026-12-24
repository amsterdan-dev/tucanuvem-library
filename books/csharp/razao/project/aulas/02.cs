using System.Globalization;

static partial class Razao
{
    static long? Centavos(string s)
    {
        if (!decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
            out var valor) || valor <= 0 || s.Length > 21) return null;
        var partes = s.Split('.');
        if (partes.Any(p => p.Length == 0 || !p.All(char.IsAsciiDigit)) ||
            (partes.Length == 2 && partes[1].Length > 2)) return null;
        try { return checked((long)(valor * 100m)); }
        catch (OverflowException) { return null; }
    }

    public static Task Aula02(bool erro, string[] args)
    {
        long? extra = erro ? (long)(1.005m * 100m) : Centavos("1.005");
        Console.WriteLine($"10.00={Centavos("10.00")} aceitou milésimo={extra.HasValue}");
        Exigir(Centavos("10.00") == 1000 && Centavos("7.5") == 750 && Centavos("0.01") == 1 &&
            Centavos("92233720368547758.07") == long.MaxValue && Centavos("92233720368547758.08") == null &&
            Centavos("1.000") == null && Centavos("01.20") == 120 &&
            Centavos("1,20") == null && Centavos("-1") == null && extra == null,
            "respeitar a unidade e o intervalo");
        return Task.CompletedTask;
    }
}
