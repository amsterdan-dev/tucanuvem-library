using System.Text.Json;

namespace Shipping;

public static class Partner
{
    public static void MapPartner(this WebApplication app, Uri url)
    {
        var seconds = app.Configuration.GetValue("PartnerSeconds", 4);
        if (seconds is < 1 or > 90) throw new InvalidOperationException("Confira PartnerSeconds.");
        var client = new HttpClient { BaseAddress = url, Timeout = TimeSpan.FromSeconds(seconds) };
        app.Lifetime.ApplicationStopped.Register(client.Dispose);

        app.MapPost("/despachos", async Task<IResult> (Parcel parcel, CancellationToken ct) =>
        {
            if (parcel.Shipment == Guid.Empty || !Postage.Accepts(parcel.Grams))
                return Results.BadRequest();
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    using var body = new StringContent(
                        JsonSerializer.Serialize(parcel, JsonSerializerOptions.Web),
                        System.Text.Encoding.UTF8, "application/json");
                    using var response = await client.PostAsync("/etiquetas", body, ct);
                    if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
                        return Results.Conflict();
                    if (!response.IsSuccessStatusCode) return Results.StatusCode(502);
                    var label = await response.Content.ReadFromJsonAsync<Label>(ct);
                    if (label is not { Number: > 0 } || label.Shipment != parcel.Shipment
                        || label.Grams != parcel.Grams) return Results.StatusCode(502);
                    return Results.Ok(label);
                }
                catch (JsonException) { return Results.StatusCode(502); }
                catch (HttpRequestException) { }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
            }
            return Results.StatusCode(504);
        });
    }
}
