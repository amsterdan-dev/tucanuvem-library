namespace Tarifa;

public static class LegacyPrinter
{
    public static string Line(int cents)
    {
        if (cents == 0) return "L|ISENTO ";
        var reais = cents / 100;
        var remainder = cents % 100;
        return FormattableString.Invariant($"P|{reais:000},{remainder:00}");
    }
}
