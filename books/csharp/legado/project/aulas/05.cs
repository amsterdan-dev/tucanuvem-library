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
        Exigir(Traduzir("L ") == "lavando" && Traduzir("E ") == "entregue" &&
            Traduzir("P  ") == "pronta" && Traduzir(" P") is null,
            "distinguir preenchimento e espaço inicial");
        string[] esperados = ["lavando","pronta","entregue","?","pronta"];
        var obtidos = new List<string>();
        foreach (var id in Amostra[..5])
        {
            var selo = (string)(await Valor(db,"select selo from ficha where id=$1",id))!;
            var estado = Traduzir(selo) ?? (erro ? "lavando" : "?");
            Console.WriteLine($"ficha={id} [{selo}] -> {estado}");
            obtidos.Add(estado);
        }
        if (erro && (!obtidos.SequenceEqual(["lavando","pronta","entregue","lavando","pronta"]) || Traduzir("X") is not null))
            throw new Exception("controle do selo sem tradução");
        Exigir(obtidos.SequenceEqual(esperados) && Traduzir("X") is null, "separar selo desconhecido de lavagem");
    }
}
