public static class Consulta
{
    public static Mapa Montar(IEnumerable<Fato> fatos)
        => Continuar(new(0, [1, 2, 3, 4]), fatos);

    public static Mapa Continuar(Mapa baseAtual, IEnumerable<Fato> fatos)
    {
        var livres = new SortedSet<int>(baseAtual.Livres);
        int versao = baseAtual.Versao;
        foreach (var f in fatos)
        {
            bool mudou = f.Cancelada is null ? livres.Remove(f.Lugar) : livres.Add(f.Lugar);
            if (!mudou || f.Versao != ++versao || f.Lugar is < 1 or > 4)
                throw new InvalidDataException("Mapa incoerente");
        }
        return new(versao, livres.ToArray());
    }
}
