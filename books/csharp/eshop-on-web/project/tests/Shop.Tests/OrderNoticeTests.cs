using Microsoft.Extensions.Logging;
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

    [Fact]
    public async Task IfTheOutboxInsertFailsThePaymentDoesNotCommit()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = store.Client();
        await StoreFixture.Login(client, await store.UserAsync());
        var product = await store.ProductAsync();
        using var quantity = await StoreFixture.Mutate(client, HttpMethod.Put, $"/api/cart/items/{product}", new SetQuantity(1));
        quantity.EnsureSuccessStatusCode();
        using var checkout = await StoreFixture.Mutate(client, HttpMethod.Post, "/api/orders",
            await StoreFixture.ConfirmCheckout(client, ct));
        var order = (await checkout.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<OrderView>(ct))!;
        Assert.Equal("AwaitingPayment", order.Status);

        await store.SetOutboxConstraint(true, ct);
        try
        {
            using var failed = await StoreFixture.Mutate(client, HttpMethod.Post, $"/api/orders/{order.Id}/sandbox-payment");
            Assert.Equal(System.Net.HttpStatusCode.InternalServerError, failed.StatusCode);
            var current = await client.GetFromJsonAsync<OrderView>($"/api/orders/{order.Id}", ct);
            Assert.Equal("AwaitingPayment", current!.Status);
            Assert.Equal(0, await store.NoticeCount(order.Id, ct));
        }
        finally
        {
            await store.SetOutboxConstraint(false, CancellationToken.None);
        }

        using var retry = await StoreFixture.Mutate(client, HttpMethod.Post, $"/api/orders/{order.Id}/sandbox-payment");
        retry.EnsureSuccessStatusCode();
        Assert.Equal(1, await store.NoticeCount(order.Id, ct));
        Assert.Equal("Paid", (await retry.Content.ReadFromJsonAsync<OrderView>(ct))!.Status);
        Assert.Null((await store.Notice(order.Id, ct)).SentAt);
        Assert.True(await store.DispatchOne(new RecordingMailer(), ct));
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

    [Fact]
    public async Task LateSmtpFailureAfterAnotherWorkerDeliveredIsNotARetry()
    {
        var ct = TestContext.Current.CancellationToken;
        var (order, _) = await PayOrder(ct);
        var first = new DelayedMailer();
        var log = new Outcomes();
        var delivery = store.DispatchOne(first, ct, log);
        try
        {
            await first.Started.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
            await store.MakeNoticeDue(order, abandoned: true, ct);
            var second = new RecordingMailer();
            Assert.True(await store.DispatchOne(second, ct));
            Assert.Equal($"order-paid-{order:N}", Assert.Single(second.Attempts));
            Assert.NotNull((await store.Notice(order, ct)).SentAt);
        }
        finally
        {
            first.Finish.TrySetResult();
            await delivery;
        }
        var receipt = await store.Notice(order, ct);
        Assert.Equal(0, receipt.Failures);
        Assert.NotNull(receipt.SentAt);
        Assert.Null(receipt.Lease);
        Assert.Equal("lease_lost", Assert.Single(log.Events).Name);
        Assert.False(await store.DispatchOne(new RecordingMailer(), ct));
    }

    private sealed class Outcomes : ILogger<OrderNoticeDispatcher>
    {
        public List<EventId> Events { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error,
            Func<TState, Exception?, string> format) => Events.Add(id);
    }

    private sealed class DelayedMailer : IShopMailer
    {
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Finish { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task Send(string email, string subject, string path, string? messageId, CancellationToken ct)
        {
            Started.TrySetResult();
            await Finish.Task.WaitAsync(ct);
            throw new SmtpException("Late SMTP failure");
        }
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
