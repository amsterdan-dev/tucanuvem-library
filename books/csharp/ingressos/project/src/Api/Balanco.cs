public record Balanco(Mapa Mapa, int Reservas, int Cancelamentos, int Pico)
{
    public static Balanco Calcular(IReadOnlyList<Fato> fatos)
    {
        Escrita.Repor(fatos);
        int reservas = 0, cancelamentos = 0, pico = 0;
        foreach (var f in fatos)
        {
            if (f.Cancelada is null) reservas++;
            else cancelamentos++;
            pico = Math.Max(pico, reservas - cancelamentos);
        }
        return new(Consulta.Montar(fatos), reservas, cancelamentos, pico);
    }
}
