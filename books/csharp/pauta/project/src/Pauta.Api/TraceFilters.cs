using Microsoft.AspNetCore.Mvc.Filters;

sealed class TraceEndpoint : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext ctx,
        EndpointFilterDelegate next)
    {
        ctx.HttpContext.Response.Headers["X-Pauta-Filtro"] = "endpoint";
        return await next(ctx);
    }
}

sealed class TraceAction : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext ctx)
    {
        ctx.HttpContext.Response.Headers["X-Pauta-Filtro"] = "action";
    }
}
