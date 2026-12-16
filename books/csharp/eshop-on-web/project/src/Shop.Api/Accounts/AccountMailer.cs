using Shop.Api.Notifications;

namespace Shop.Api.Accounts;

internal sealed class AccountMailer(IShopMailer mailer)
{
    public Task Send(string email, string subject, string path, CancellationToken ct) =>
        mailer.Send(email, subject, path, messageId: null, ct);
}
