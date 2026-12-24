public static class Citacao
{
    public static Consulta Revisar(Fonte fonte, Redacao? r)
    {
        if (r == null || r.FonteId != fonte.Id || string.IsNullOrWhiteSpace(r.Frase)
            || r.Frase.Length > 600) return new(fonte, null, "Sem citação verificável.");
        var alerta = r.Frase.Contains("garantid", StringComparison.OrdinalIgnoreCase)
            || fonte.Texto.Contains("12h") && !r.Frase.Contains("12h");
        return new(fonte, r, alerta ? "Rever promessa ou corte." : "Conferir sentido com a fonte.");
    }
}
