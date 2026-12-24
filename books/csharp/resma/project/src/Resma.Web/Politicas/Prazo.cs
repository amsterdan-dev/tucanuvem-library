public record Previsao(string Fonte, string Resumo, DateOnly Entrada, DateOnly Entrega);
public static class Prazo
{
    static bool Util(DateOnly d) => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    static DateOnly Proximo(DateOnly d)
    {
        do { d = d.AddDays(1); } while (!Util(d));
        return d;
    }

    public static Previsao? Calcular(string empresa, string? bairro, DateTimeOffset local)
    {
        var dia = DateOnly.FromDateTime(local.DateTime);
        var f = Importador.Obter(empresa, bairro, dia);
        if (f == null || f.Id is not ("aurora1" or "aurora2")) return null;
        var entrada = Util(dia) && local.Hour < 12 ? dia : Proximo(dia);
        var fim = Proximo(entrada);
        if (f.Id == "aurora2") fim = Proximo(fim);
        return new(f.Id, f.Resumo, entrada, fim);
    }
}
