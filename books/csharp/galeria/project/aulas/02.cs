static partial class Galeria
{
    static async Task<JsonNode> Executar(ISchema esquema, string consulta, Inputs? variaveis = null,
        IServiceProvider? servicos = null, IEnumerable<GraphQL.Validation.IValidationRule>? regras = null)
    {
        var executor = servicos?.GetService<IDocumentExecuter>() ?? new DocumentExecuter();
        var resultado = await executor.ExecuteAsync(o => {
            o.Schema = esquema;
            o.Query = consulta;
            o.Variables = variaveis;
            o.RequestServices = servicos;
            if (regras != null) o.ValidationRules = regras;
        });
        var texto = new GraphQLSerializer().Serialize(resultado);
        Console.WriteLine(texto);
        return JsonNode.Parse(texto)!;
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        var chamadas = 0;
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field<NonNullGraphType<StringGraphType>>("titulo")
            .Resolve(_ => { chamadas++; return obras[0].Titulo; });
        if (erro) raiz.Field<StringGraphType>("segredo").Resolve(_ => { chamadas++; return "interno"; });
        using var esquema = new Schema { Query = raiz };
        var a = await Executar(esquema, "{ titulo }");
        var b = await Executar(esquema, "{ segredo }");
        Exigir((string)a["data"]!["titulo"]! == "Vento" && b["errors"] != null && chamadas == 1,
            "impedir execução de seleção desconhecida");
    }
}
