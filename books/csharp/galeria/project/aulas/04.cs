static partial class Galeria
{
    record Pedido(string Query, Dictionary<string, object?>? Variables = null);
    static void Mapear(WebApplication app, ISchema esquema,
        IEnumerable<GraphQL.Validation.IValidationRule>? regras = null)
    {
        app.MapPost("/graphql", async (HttpContext ctx) => {
            if (!ctx.Request.HasJsonContentType())
                return TypedResults.StatusCode(StatusCodes.Status415UnsupportedMediaType);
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
        const string documento = "{ destaque { titulo } }";
        var corpo = JsonSerializer.Serialize(new Pedido(documento), JsonSerializerOptions.Web);
        using var texto = await http.PostAsync("/graphql", new StringContent(corpo, Encoding.UTF8, "text/plain"));
        Exigir(texto.StatusCode == HttpStatusCode.UnsupportedMediaType, "recusar JSON servido como texto");
        using var invalida = await http.PostAsync("/graphql", new StringContent("{", Encoding.UTF8, "application/json"));
        Exigir(invalida.StatusCode == HttpStatusCode.BadRequest, "recusar JSON incompleto");
        using var resposta = await http.PostAsJsonAsync(erro ? "/rest" : "/graphql",
            new Pedido(documento));
        Console.WriteLine($"HTTP {(int)resposta.StatusCode}");
        static async Task<bool> Destaque(HttpResponseMessage r)
        {
            if (r.StatusCode != HttpStatusCode.OK) return false;
            var objeto = await r.Content.ReadFromJsonAsync<JsonNode>();
            return objeto?["errors"] is null &&
                (string?)objeto?["data"]?["destaque"]?["titulo"] == "Vento";
        }
        Exigir(await Destaque(resposta), "enviar o pedido à rota de consulta");
        using var outro = await http.PostAsync("/graphql",
            new StringContent(corpo, Encoding.UTF8, "application/vnd.galeria+json"));
        Exigir(await Destaque(outro), "reconhecer o sufixo JSON");
    }
}
