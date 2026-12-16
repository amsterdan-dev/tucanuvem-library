using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Net.Mail;
using Shop.Api.Notifications;
using Shop.Api.Ordering;

namespace Shop.Tests;

public sealed class OrderNoticeTests(StoreFixture store) : IClassFixture<StoreFixture>
{
    [Fact]
    public async Task PaidOrderQueuesOneReceiptAndASecondWorkerDoesNotSendItAgainAfterRetry()
    {
        var ct = TestContext.Current.CancellationToken;
        var (order, buyer) = await PayOrder(ct);
        var mailer = new RecordingMailer { Offline = true };
        var pending = await store.Notice(order, ct);
        Assert.Null(pending.SentAt);
        Assert.Equal(buyer, pending.Recipient);

        Assert.True(await store.DispatchOne(mailer, ct));
        var failed = await store.Notice(order, ct);
        Assert.Null(failed.SentAt);
        Assert.Equal(1, failed.Failures);
        Assert.True(failed.AvailableAt > DateTimeOffset.UtcNow);
        Assert.False(await store.DispatchOne(mailer, ct));

        var originalId = Assert.Single(mailer.Attempts);
        await store.MakeNoticeDue(order, abandoned: false, ct);
        mailer.Offline = false;
        var claimed = await Task.WhenAll(store.DispatchOne(mailer, ct), store.DispatchOne(mailer, ct));
        Assert.Single(claimed, result => result);
        Assert.Equal([originalId, originalId], mailer.Attempts.ToArray());
        Assert.NotNull((await store.Notice(order, ct)).SentAt);
        Assert.False(await store.DispatchOne(mailer, ct));
    }

    [Fact]
    public async Task AnExpiredWorkerLeaseCanBeReclaimed()
    {
        var ct = TestContext.Current.CancellationToken;
        var (order, _) = await PayOrder(ct);
        await store.MakeNoticeDue(order, abandoned: true, ct);
        var mailer = new RecordingMailer();

        Assert.True(await store.DispatchOne(mailer, ct));
        Assert.Equal($"order-paid-{order:N}", Assert.Single(mailer.Attempts));
        var sent = await store.Notice(order, ct);
        Assert.NotNull(sent.SentAt);
        Assert.Null(sent.Lease);
        Assert.False(await store.DispatchOne(mailer, ct));
    }

    private async Task<(Guid Order, string Buyer)> PayOrder(CancellationToken ct)
    {
        using var client = store.Client();
        var buyer = await store.UserAsync();
        await StoreFixture.Login(client, buyer);
        var product = await store.ProductAsync();
        using var quantity = await StoreFixture.Mutate(client, HttpMethod.Put, $"/api/cart/items/{product}", new SetQuantity(1));
        quantity.EnsureSuccessStatusCode();
        using var checkout = await StoreFixture.Mutate(client, HttpMethod.Post, "/api/orders",
            await StoreFixture.ConfirmCheckout(client, ct));
        var order = (await checkout.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<OrderView>(ct))!.Id;
        for (var i = 0; i < 2; i++)
        {
            using var payment = await StoreFixture.Mutate(client, HttpMethod.Post, $"/api/orders/{order}/sandbox-payment");
            payment.EnsureSuccessStatusCode();
        }
        return (order, buyer);
    }

    private sealed class RecordingMailer : IShopMailer
    {
        public ConcurrentQueue<string> Attempts { get; } = new();
        public bool Offline { get; set; }

        public async Task Send(string email, string subject, string path, string? messageId, CancellationToken ct)
        {
            Attempts.Enqueue(messageId!);
            if (Offline) throw new SmtpException("Test SMTP unavailable");
            await Task.Delay(100, ct);
        }
    }
}
