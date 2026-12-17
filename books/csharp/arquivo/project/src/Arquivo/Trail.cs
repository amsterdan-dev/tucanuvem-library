public sealed class Trail(RequestDelegate next, ILogger<Trail> log)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        await next(context);
        if (route != null)
            log.LogInformation("Arquivo {Trace} {Route} {Status}",
                context.TraceIdentifier, route, context.Response.StatusCode);
    }
}
