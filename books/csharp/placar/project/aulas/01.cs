static partial class Placar
{
    public record Linha(string Equipe, int Pontos, long Lugar);
    static readonly Linha[] Esperado = [
        new("caju", 18, 1), new("duna", 18, 1), new("lago", 12, 3)
    ];

    public static Task Aula01(bool erro, string[] args)
    {
        (string Equipe, int Pontos)[] inscricoes = [("duna", 18), ("lago", 12), ("caju", 18)];
        var ordem = inscricoes.OrderByDescending(x => x.Pontos)
                              .ThenBy(x => x.Equipe, StringComparer.Ordinal);
        var placar = ordem.Select((x, i) => new Linha(x.Equipe, x.Pontos,
            erro ? i + 1 : 1 + inscricoes.Count(y => y.Pontos > x.Pontos))).ToArray();
        Console.WriteLine(string.Join(",", placar.Select(l => l.Equipe)));
        Console.WriteLine(string.Join(",", placar.Select(l => l.Lugar)));
        Exigir(placar.SequenceEqual(Esperado), "desempate inventado");
        return Task.CompletedTask;
    }
}
