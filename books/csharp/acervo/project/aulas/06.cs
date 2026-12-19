static partial class Acervo
{
    static object Pedido(string texto, bool peso = true) => new { multi_match = new {
        query = texto, fields = new[] { peso ? "titulo^4" : "titulo", peso ? "descricao" : "descricao^8" }
    } };
    public static async Task Aula06(bool erro, string[] args)
    {
        await Semear("ordem");
        var corpo = new { query = Pedido("praca artes", !erro) };
        var lista = await Buscar("ordem", corpo);
        var motivo = await Enviar("POST", "ordem/_explain/F-01", corpo);
        foreach (var h in lista) Console.WriteLine($"{Id(h)} nota={h!["_score"]}");
        Console.WriteLine(motivo["explanation"]!["description"]);
        Exigir((bool)motivo["matched"]! && Id(lista[0]) == "F-01", "pôr o título na frente");
    }
}
