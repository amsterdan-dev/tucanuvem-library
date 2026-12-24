static partial class Galeria
{
    static Schema ComNota(bool equipe, bool obrigatoria)
    {
        var tipo = Etiqueta();
        IGraphType contrato = obrigatoria ? new NonNullGraphType(new StringGraphType()) : new StringGraphType();
        tipo.Field("nota", contrato).Resolve(_ =>
            equipe ? "Rever moldura" : throw new ExecutionError("Nota reservada"));
        return Exposicao(equipe, false, tipo);
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        const string q = "{ obra(id:1){ titulo nota } }";
        using var publico = ComNota(false, erro);
        using var interno = ComNota(true, false);
        var a = await Executar(publico, q);
        var b = await Executar(interno, q);
        var item = a["data"]!["obra"];
        Exigir(item is JsonObject obra && (string)obra["titulo"]! == "Vento" &&
            obra.ContainsKey("nota") && obra["nota"] == null &&
            a["errors"] is JsonArray { Count: 1 } erros &&
            (string?)erros[0]?["message"] == "Nota reservada" &&
            JsonNode.DeepEquals(erros[0]?["path"], new JsonArray("obra", "nota")) &&
            b["errors"] == null &&
            (string)b["data"]!["obra"]!["nota"]! == "Rever moldura", "manter o título sem revelar a nota");
    }
}
