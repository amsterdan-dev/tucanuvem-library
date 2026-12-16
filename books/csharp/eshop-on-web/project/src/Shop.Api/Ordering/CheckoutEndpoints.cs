using System.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using Shop.Api.Telemetry;
using Shop.Application.Checkout;

namespace Shop.Api.Ordering;

public sealed record CheckoutConflict(string Detail, CheckoutSummary? Summary);

internal static class CheckoutEndpoints
{
    internal static async Task<Results<Ok<OrderView>, Conflict<CheckoutConflict>>> Checkout(CheckoutInput input, HttpContext context, PlaceOrder checkout, CancellationToken ct)
    {
        using var activity = ShopTelemetry.Activities.StartActivity("checkout");
        var start = Stopwatch.GetTimestamp();
        var outcome = "error";
        try
        {
            var order = await checkout.Execute(ShoppingSession.Buyer(context)!.Value, input, ct);
            outcome = "accepted";
            return TypedResults.Ok(OrderView.From(order));
        }
        catch (CheckoutRejected rejection)
        {
            if (rejection.Issue == CheckoutIssue.InvalidInput)
            {
                outcome = "rejected";
                throw HttpErrors.Invalid(rejection.Message);
            }
            outcome = "conflict";
            return TypedResults.Conflict(new CheckoutConflict(rejection.Message, rejection.Summary));
        }
        finally
        {
            activity?.SetTag("shop.outcome", outcome);
            if (outcome == "error") activity?.SetStatus(ActivityStatusCode.Error);
            var tag = new KeyValuePair<string, object?>("outcome", outcome);
            ShopTelemetry.Checkouts.Add(1, tag);
            ShopTelemetry.CheckoutDuration.Record(Stopwatch.GetElapsedTime(start).TotalSeconds, tag);
        }
    }

    internal static async Task<OrderView> GetCheckoutAttempt(Guid requestId, HttpContext context, PlaceOrder checkout, CancellationToken ct)
    {
        var order = await checkout.FindAttempt(ShoppingSession.Buyer(context)!.Value, requestId, ct)
            ?? throw HttpErrors.Missing("Tentativa de checkout não encontrada.");
        return OrderView.From(order);
    }
}
