using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace Order_Management_System.Notifications
{
    public class SmtpEmailService : IEmailService
    {
        private readonly EmailOptions _options;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IOptions<EmailOptions> options, ILogger<SmtpEmailService> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public async Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_options.Host))
            {
                // SMTP is not configured (local development): only log that a mail would be sent.
                _logger.LogInformation("Email not sent (SMTP host is not configured). To: {To}, Subject: {Subject}", to, subject);
                return;
            }

            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.UseSsl
            };

            if (!string.IsNullOrWhiteSpace(_options.User))
                client.Credentials = new NetworkCredential(_options.User, _options.Password);

            using var message = new MailMessage(_options.From, to, subject, body);
            await client.SendMailAsync(message, cancellationToken);
        }
    }
}
