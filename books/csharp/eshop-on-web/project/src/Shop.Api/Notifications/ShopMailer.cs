using System.Net;
using System.Net.Mail;
using System.Text;

namespace Shop.Api.Notifications;

internal interface IShopMailer
{
    Task Send(string email, string subject, string path, string? messageId, CancellationToken ct);
}

internal sealed class ShopMailer(IConfiguration settings) : IShopMailer
{
    public async Task Send(string email, string subject, string path, string? messageId, CancellationToken ct)
    {
        var origin = new Uri(settings["Shop:PublicOrigin"] ?? "http://127.0.0.1:5110");
        var url = new Uri(origin, path).AbsoluteUri;
        using var message = new MailMessage(settings["Mail:From"] ?? "loja@example.test", email, subject, url)
        {
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8
        };
        if (messageId is not null)
            message.Headers.Add("Message-ID", $"<{messageId}@{origin.IdnHost}>");
        using var smtp = new SmtpClient(settings["Mail:Host"] ?? "localhost", settings.GetValue("Mail:Port", 1025))
        {
            EnableSsl = settings.GetValue<bool>("Mail:Tls")
        };
        if (settings["Mail:Username"] is { Length: > 0 } username)
            smtp.Credentials = new NetworkCredential(username, SecretFile.Read(settings["Mail:PasswordFile"]) ?? settings["Mail:Password"]);

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        await smtp.SendMailAsync(message, deadline.Token);
    }
}
