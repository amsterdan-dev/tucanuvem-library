static partial class Galeria
{
    record Obra(int Id, string Titulo, int Artista, bool Publica = true);
    static readonly Obra[] obras = [
        new(1, "Vento", 7), new(2, "Pátio", 8), new(3, "Riacho", 7),
        new(4, "Amanhã", 8, false)
    ];

    public static Task Aula01(bool erro, string[] args)
    {
        var o = obras[0];
        object etiqueta = erro ? o : new { titulo = o.Titulo };
        var json = JsonSerializer.SerializeToNode(etiqueta, JsonSerializerOptions.Web)!.AsObject();
        Console.WriteLine(json.ToJsonString());
        Exigir(json.Count == 1 && (string)json["titulo"]! == "Vento", "responder somente com o título");
        return Task.CompletedTask;
    }
}
