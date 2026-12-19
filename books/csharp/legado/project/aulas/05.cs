static partial class Legado
{
    static string? Traduzir(string selo) => selo.TrimEnd(' ') switch
    {
        "L" => "lavando",
        "P" => "pronta",
        "E" => "entregue",
        _ => null
    };

    public static async Task Aula05(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        string[] esperados = ["lavando","pronta","entregue","?","pronta"];
        var obtidos = new List<string>();
        foreach (var id in Amostra[..5])
        {
            var selo = (string)(await Valor(db,"select selo from ficha where id=$1",id))!;
            var estado = Traduzir(selo) ?? (erro ? "lavando" : "?");
            Console.WriteLine($"ficha={id} [{selo}] -> {estado}");
            obtidos.Add(estado);
        }
        Exigir(obtidos.SequenceEqual(esperados) && Traduzir("X") is null, "separar selo desconhecido de lavagem");
    }
}
