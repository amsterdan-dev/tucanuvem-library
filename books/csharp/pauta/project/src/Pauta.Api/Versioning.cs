using Microsoft.Net.Http.Headers;

record Snapshot(Ticket Value, Guid Version)
{
    public string Tag => $"\"{Version:N}\"";
}

static class Versioning
{
    private static bool ValidList(IList<EntityTagHeaderValue> tags) =>
        tags.Count > 0 && (tags.Count == 1 || !tags.Any(t => t.Equals(EntityTagHeaderValue.Any)));

    private static IResult InvalidTag() =>
        Results.Problem(statusCode: 400, title: "Etiqueta inválida.");

    public static IResult Read(HttpContext context, Snapshot snapshot)
    {
        var tag = new EntityTagHeaderValue(snapshot.Tag);
        if (context.Request.Headers.TryGetValue("If-Match", out var required))
        {
            if (!EntityTagHeaderValue.TryParseStrictList(required, out var tagsRequired)
                || !ValidList(tagsRequired))
                return InvalidTag();
            if (!tagsRequired.Any(t => t.Equals(EntityTagHeaderValue.Any) || t.Compare(tag, true)))
                return Results.Problem(statusCode: 412, title: "A etiqueta não corresponde à versão atual.");
        }
        bool unchanged = false;
        if (context.Request.Headers.TryGetValue("If-None-Match", out var raw))
        {
            if (!EntityTagHeaderValue.TryParseStrictList(raw, out var tags) || !ValidList(tags))
                return InvalidTag();
            unchanged = tags.Any(t => t.Equals(EntityTagHeaderValue.Any) || t.Compare(tag, false));
        }
        context.Response.Headers.ETag = snapshot.Tag;
        context.Response.Headers.CacheControl = "private, no-cache";
        if (unchanged) return Results.StatusCode(304);
        return TypedResults.Ok(snapshot.Value);
    }

    public static IResult? Require(HttpContext context, out string[] expected)
    {
        expected = [];
        if (!context.Request.Headers.TryGetValue("If-Match", out var raw))
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Problem(statusCode: 428, title: "Envie a etiqueta da leitura.");
        }
        if (!EntityTagHeaderValue.TryParseStrictList(raw, out var tags)
            || tags.Count == 0 || tags.Any(t => t.Equals(EntityTagHeaderValue.Any)))
            return Results.Problem(statusCode: 400, title: "Forneça etiquetas explícitas.");

        var allowed = tags.Where(t => !t.IsWeak);
        if (context.Request.Headers.TryGetValue("If-None-Match", out var other))
        {
            if (!EntityTagHeaderValue.TryParseStrictList(other, out var excluded) || !ValidList(excluded))
                return InvalidTag();
            allowed = allowed.Where(candidate =>
                !excluded.Any(t => t.Equals(EntityTagHeaderValue.Any) || t.Compare(candidate, false)));
        }

        expected = allowed.Select(t => t.ToString()).ToArray();
        return null;
    }
}
