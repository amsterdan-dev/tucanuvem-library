using Shop.Application.Ordering;

namespace Shop.Api.Ordering;

internal static class OrderingEndpoints
{
    public static void MapOrdering(this RouteGroupBuilder api)
    {
        var basket = api.MapGroup("/cart").WithTags("Carrinho");
        basket.MapGet("/", (HttpContext context, Shopping shop, CancellationToken ct) =>
            shop.Basket(ShoppingSession.Owner(context), ct)).WithName("getCart");
        basket.MapPut("/items/{productId:int}", (int productId, SetQuantity input, HttpContext context, Shopping shop, CancellationToken ct) =>
            shop.SetQuantity(ShoppingSession.Owner(context, create: true), productId, input.Quantity, ct))
            .WithName("setCartQuantity").ShopProblems();

        basket.MapPost("/items/{productId:int}/increment", (int productId, HttpContext context, Shopping shop, CancellationToken ct) =>
            shop.SetQuantity(ShoppingSession.Owner(context, create: true), productId, 1, ct, increment: true))
            .WithName("addCartItem").ShopProblems();

        var orders = api.MapGroup("/orders").RequireAuthorization().WithTags("Pedidos");
        orders.MapGet("/", (HttpContext context, Shopping shop, CancellationToken ct) =>
            shop.Orders(Buyer(context), ct)).WithName("getOrders").ShopProblems();
        orders.MapGet("/{id:guid}", (Guid id, HttpContext context, Shopping shop, CancellationToken ct) =>
            shop.Find(Buyer(context), id, ct)).WithName("getOrder").ShopProblems();
        orders.MapPost("/", CheckoutEndpoints.Checkout).WithName("checkout").ShopProblems(includeConflict: false);
        orders.MapGet("/attempts/{requestId:guid}", CheckoutEndpoints.GetCheckoutAttempt)
            .WithName("getCheckoutAttempt").ShopProblems();
        orders.MapPost("/{id:guid}/sandbox-payment", Pay).WithName("payOrder").ShopProblems();
        orders.MapPost("/{id:guid}/cancel", Cancel).WithName("cancelOrder").ShopProblems();
    }

    private static async Task<OrderView> Pay(Guid id, HttpContext context, OrderLifecycle orders,
        IConfiguration configuration, CancellationToken ct)
    {
        if (!configuration.GetValue<bool>("Shop:SandboxPayments"))
            throw HttpErrors.Conflict("O simulador de pagamento está desativado.");

        try { return OrderView.From(await orders.Pay(new(Buyer(context), id), ct)); }
        catch (OrderRejected rejection) { throw ToHttpError(rejection); }
    }

    private static async Task<OrderView> Cancel(Guid id, HttpContext context, OrderLifecycle orders, CancellationToken ct)
    {
        try { return OrderView.From(await orders.Cancel(new(Buyer(context), id), ct)); }
        catch (OrderRejected rejection) { throw ToHttpError(rejection); }
    }

    private static ShopException ToHttpError(OrderRejected rejection) =>
        rejection.Issue == OrderIssue.NotFound ? HttpErrors.Missing(rejection.Message) : HttpErrors.Conflict(rejection.Message);

    private static Guid Buyer(HttpContext context) => ShoppingSession.Buyer(context)!.Value;
}
