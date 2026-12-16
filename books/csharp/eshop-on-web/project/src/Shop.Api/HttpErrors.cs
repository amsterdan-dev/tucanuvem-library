namespace Shop.Api;

public sealed class ShopException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

internal static class HttpErrors
{
    public static ShopException Invalid(string message) => new(400, message);
    public static ShopException Missing(string message) => new(404, message);
    public static ShopException Conflict(string message) => new(409, message);

    public static RouteHandlerBuilder ShopProblems(this RouteHandlerBuilder endpoint, bool includeConflict = true)
    {
        endpoint.ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404);
        if (includeConflict) endpoint.ProducesProblem(409);
        return endpoint.ProducesProblem(429);
    }
}
