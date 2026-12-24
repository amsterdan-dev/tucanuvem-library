static partial class Galeria
{
    public static async Task Aula14(bool erro, string[] args)
    {
        await MontarMostra();
        var bd = new Leituras();
        using var esquema = Atual(bd, erro);
        await using var app = Servidor();
        Mapear(app, esquema, Limites());
        using var http = await Cliente(app);
        async Task<JsonNode> Enviar(string q)
        {
            using var resposta = await http.PostAsJsonAsync("/graphql", new Pedido(q));
            resposta.EnsureSuccessStatusCode();
            return (await resposta.Content.ReadFromJsonAsync<JsonNode>())!;
        }
        var antigo = await Enviar(Totem);
        var uma = bd.Total;
        bd.Total = 0;
        var guia = await Enviar(Guia);
        var duas = bd.Total;
        bd.Total = 0;
        var abuso = await Enviar(Larga.Replace("titulo", "nome"));
        int bloqueada = bd.Total;
        bd.Total = 0;
        await using var db = await Abrir();
        await Alterar(db, "update artista set nome='Luz do Sul' where id=7");
        var outra = await Enviar(Guia);
        int retorno = bd.Total;
        bd.Total = 0;
        string fim = (string)guia["data"]!["obras"]![2]!["cursor"]!;
        var depois = await Enviar("{ obras(apos:" + JsonSerializer.Serialize(fim) + "){ nome } }");
        var vazia = JsonNode.Parse("""{"data":{"obras":[]}}""");
        if (!JsonNode.DeepEquals(depois, vazia) || bd.Total != 1)
            throw new Exception("a próxima página deve estar vazia");
        var esperada = JsonNode.Parse(RespostaTotem);
        static string[] Coluna(JsonNode r, string campo) => r["data"]!["obras"]!.AsArray()
            .Select(i => (string)i![campo]!).ToArray();
        Console.WriteLine($"SQL totem={uma} guia={duas} larga={bloqueada} retorno={retorno} fim={bd.Total}");
        Exigir(JsonNode.DeepEquals(antigo, esperada) && Cursores(guia) && Cursores(outra) &&
            Coluna(guia,"nome").SequenceEqual(["Vento","Pátio","Riacho"]) &&
            Coluna(guia,"autoria").SequenceEqual(["Luz","Bia","Luz"]) &&
            (string?)abuso["errors"]?[0]?["extensions"]?["code"] == "COMPLEXITY" && uma == 1 && duas == 2 && bloqueada == 0 &&
            Coluna(outra,"nome").SequenceEqual(["Vento","Pátio","Riacho"]) &&
            retorno == 2 && Coluna(outra,"autoria").SequenceEqual(["Luz do Sul","Bia","Luz do Sul"]),
            "inaugurar com dois clientes e orçamento");
    }
}
