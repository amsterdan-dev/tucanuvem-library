static partial class Placar
{
    public record Linha(string Equipe, int Pontos, long Lugar);
    static readonly Linha[] Esperado = [
        new("caju", 18, 1), new("duna", 18, 1), new("lago", 12, 3)
    ];

    public static Task Aula01(bool erro, string[] args)
    {
        var placar = Esperado.Select((x, i) => x with {
            Lugar = erro ? i + 1 : 1 + Esperado.Count(y => y.Pontos > x.Pontos)
        }).ToArray();
        Console.WriteLine(string.Join(",", placar.Select(l => l.Lugar)));
        Exigir(placar.SequenceEqual(Esperado), "desempate inventado");
        return Task.CompletedTask;
    }
}
