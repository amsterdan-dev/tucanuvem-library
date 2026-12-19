static partial class Galeria
{
    record Pedido(string Query, Dictionary<string, object?>? Variables = null);
    static void Mapear(WebApplication app, ISchema esquema,
        IEnumerable<GraphQL.Validation.IValidationRule>? regras = null)
    {
        app.MapPost("/graphql", async (HttpContext ctx) => {
            var leitor = new GraphQLSerializer();
            GraphQL.Transport.GraphQLRequest? req;
            try
            {
                req = await leitor.ReadAsync<GraphQL.Transport.GraphQLRequest>(
                    ctx.Request.Body, ctx.RequestAborted);
            }
            catch (JsonException) { return Results.BadRequest(); }
            if (string.IsNullOrWhiteSpace(req?.Query) || req.OperationName != null)
                return Results.BadRequest();
            var json = await Executar(esquema, req.Query, req.Variables, ctx.RequestServices, regras);
            return Results.Json(json);
        });
    }

    public static async Task Aula04(bool erro, string[] args)
    {
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("destaque", Etiqueta()).Resolve(_ => obras[0]);
        using var esquema = new Schema { Query = raiz };
        await using var app = Servidor();
        Mapear(app, esquema);
        using var http = await Cliente(app);
        using var invalida = await http.PostAsync("/graphql", new StringContent("{", Encoding.UTF8, "application/json"));
        Exigir(invalida.StatusCode == HttpStatusCode.BadRequest, "recusar JSON incompleto");
        using var resposta = await http.PostAsJsonAsync(erro ? "/rest" : "/graphql",
            new Pedido("{ destaque { titulo } }"));
        Console.WriteLine($"HTTP {(int)resposta.StatusCode}");
        Exigir(resposta.IsSuccessStatusCode &&
            (await resposta.Content.ReadAsStringAsync()).Contains("Vento"), "enviar o pedido à rota de consulta");
    }
}
