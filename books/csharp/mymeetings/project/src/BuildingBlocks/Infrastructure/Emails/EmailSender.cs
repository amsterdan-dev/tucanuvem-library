using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.BuildingBlocks.Application.Emails;
using Dapper;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Serilog;

namespace CompanyName.MyMeetings.BuildingBlocks.Infrastructure.Emails
{
    public class EmailSender : IEmailSender
    {
        private readonly ILogger _logger;

        private readonly EmailsConfiguration _configuration;

        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public EmailSender(
            ILogger logger,
            EmailsConfiguration configuration,
            ISqlConnectionFactory sqlConnectionFactory)
        {
            _logger = logger;
            _configuration = configuration;
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task SendEmail(EmailMessage message)
        {
            var sqlConnection = _sqlConnectionFactory.GetOpenConnection();

            await sqlConnection.ExecuteScalarAsync(
                "INSERT INTO app.emails (id, \"from\", \"to\", subject, content, date) " +
                "VALUES (@Id, @From, @To, @Subject, @Content, @Date) ",
                new
                {
                    Id = Guid.NewGuid(),
                    From = _configuration.FromEmail,
                    message.To,
                    message.Subject,
                    message.Content,
                    Date = DateTime.UtcNow
                });

            if (!string.IsNullOrEmpty(_configuration.SmtpHost))
            {
                var email = new MimeMessage
                {
                    Subject = message.Subject,
                    Body = new TextPart("html") { Text = message.Content }
                };
                email.From.Add(MailboxAddress.Parse(_configuration.FromEmail));
                email.To.Add(new MailboxAddress(string.Empty, message.To));

                using var smtp = new SmtpClient { Timeout = 10000 };
                await smtp.ConnectAsync(_configuration.SmtpHost, _configuration.SmtpPort, SecureSocketOptions.StartTlsWhenAvailable);
                await smtp.SendAsync(new SendRequest(email));
                await smtp.DisconnectAsync(true);
            }

            _logger.Information("Email processed");
        }
    }
}
