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
                var hasId = ctx.Description.ParameterDescriptions.Any(p =>
                    p.Name == "id" && p.Source == Microsoft.AspNetCore.Mvc.ModelBinding.BindingSource.Path);
                if (route.EndsWith("/encerramento"))
                {
                    op.Security = [new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", ctx.Document)] = []
                    }];
                }
                else if (method == "PUT")
                {
                    Header(op, "If-Match", true);
                    Header(op, "If-None-Match", false);
                }
                else if (method == "POST") Header(op, "Idempotency-Key", false);
                else if (method == "GET" && hasId)
                {
                    Header(op, "If-Match", false);
                    Header(op, "If-None-Match", false);
                }

                if (op.Responses is { } responses)
                {
                    if (responses.TryGetValue("201", out var created))
                        Output(created, "Location");
                    if (responses.TryGetValue("200", out var ok) && hasId)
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
