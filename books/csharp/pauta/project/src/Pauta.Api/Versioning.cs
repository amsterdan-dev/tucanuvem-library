using Microsoft.Net.Http.Headers;

record Snapshot(Ticket Value, Guid Version)
{
    public string Tag => $"\"{Version:N}\"";
}

static class Versioning
{
    public static IResult Read(HttpContext context, Snapshot snapshot)
    {
        var tag = new EntityTagHeaderValue(snapshot.Tag);
        context.Response.Headers.ETag = snapshot.Tag;
        context.Response.Headers.CacheControl = "private, no-cache";
        if (context.Request.Headers.TryGetValue("If-None-Match", out var raw)
            && EntityTagHeaderValue.TryParseStrictList(raw, out var tags)
            && tags.Any(t => t.Equals(EntityTagHeaderValue.Any) || t.Compare(tag, false)))
            return Results.StatusCode(304);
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

        expected = tags.Where(t => !t.IsWeak).Select(t => t.ToString()).ToArray();
        return null;
    }
}
