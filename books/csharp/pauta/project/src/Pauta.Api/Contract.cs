using Microsoft.OpenApi;

static class Contract
{
    public static void AddContract(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.ShouldInclude = d => d.RelativePath?.StartsWith("chamados") == true;
            options.AddDocumentTransformer((doc, _, _) =>
            {
                doc.Info.Title = "Pauta";
                doc.Components ??= new OpenApiComponents();
                doc.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                doc.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                    { Type = SecuritySchemeType.Http, Scheme = "bearer" };
                return Task.CompletedTask;
            });
            options.AddOperationTransformer((op, ctx, _) =>
            {
                var route = ctx.Description.RelativePath!;
                var method = ctx.Description.HttpMethod;
                if (route.EndsWith("/encerramento"))
                {
                    op.Security = [new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", ctx.Document)] = []
                    }];
                }
                else if (method == "PUT") Header(op, "If-Match", true);
                else if (method == "POST") Header(op, "Idempotency-Key", false);
                else if (method == "GET" && route.Contains("{id}"))
                    Header(op, "If-None-Match", false);

                if (op.Responses is { } responses)
                {
                    if (responses.TryGetValue("201", out var created))
                        Output(created, "Location");
                    if (responses.TryGetValue("200", out var ok) && route.Contains("{id}"))
                        Output(ok, "ETag");
                }
                return Task.CompletedTask;
            });
        });
    }

    private static void Header(OpenApiOperation op, string name, bool required)
    {
        op.Parameters ??= [];
        op.Parameters.Add(new OpenApiParameter
        {
            In = ParameterLocation.Header, Name = name, Required = required,
            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
        });
    }

    private static void Output(IOpenApiResponse response, string name)
    {
        if (response is OpenApiResponse item)
        {
            item.Headers ??= new Dictionary<string, IOpenApiHeader>();
            item.Headers[name] = new OpenApiHeader
                { Schema = new OpenApiSchema { Type = JsonSchemaType.String } };
        }
    }
}
