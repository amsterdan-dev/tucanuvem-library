public sealed partial class Trail(RequestDelegate next, ILogger<Trail> log)
{
    [LoggerMessage(EventId = 1201, Level = LogLevel.Information,
        Message = "Arquivo {Trace} {Route} {Status}")]
    private static partial void Completed(ILogger logger, string trace, string route, int status);

    public async Task InvokeAsync(HttpContext context)
    {
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        await next(context);
        if (route != null)
            Completed(log, context.TraceIdentifier, route, context.Response.StatusCode);
    }
}
