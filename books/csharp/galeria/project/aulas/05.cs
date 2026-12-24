static partial class Galeria
{
    static Inputs Variaveis(string json) => new GraphQLSerializer().Deserialize<Inputs>(json)!;
    public static async Task Aula05(bool erro, string[] args)
    {
        var chamadas = 0;
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("obra", Etiqueta()).Argument<NonNullGraphType<IntGraphType>>("id")
            .Resolve(c => {
                chamadas++;
                int id = c.GetArgument<int>("id");
                return obras.SingleOrDefault(o => o.Id == id && o.Publica);
            });
        using var esquema = new Schema { Query = raiz };
        const string q = "query Ver($n:Int!){ ficha:obra(id:$n){ titulo } }";
        var a = await Executar(esquema, q, Variaveis("""{"n":2}"""));
        var b = await Executar(esquema, q, Variaveis("""{"n":99}"""));
        var c = await Executar(esquema, q, Variaveis(erro ? """{"n":0}""" : """{"n":"x"}"""));
        Exigir((string)a["data"]!["ficha"]!["titulo"]! == "Pátio" &&
            b["errors"] == null && b["data"] is JsonObject dados &&
            dados.ContainsKey("ficha") && dados["ficha"] == null &&
            c["errors"] != null && chamadas == 2, "recusar variável de tipo incompatível");
    }
}
