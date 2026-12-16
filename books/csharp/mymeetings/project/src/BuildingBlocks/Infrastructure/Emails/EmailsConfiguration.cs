namespace CompanyName.MyMeetings.BuildingBlocks.Infrastructure.Emails
{
    public class EmailsConfiguration
    {
        public EmailsConfiguration(string fromEmail, string smtpHost = null, int smtpPort = 1025)
        {
            FromEmail = fromEmail;
            SmtpHost = smtpHost;
            SmtpPort = smtpPort;
        }

        public string FromEmail { get; }

        public string SmtpHost { get; }

        public int SmtpPort { get; }
    }
}