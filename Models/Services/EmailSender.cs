
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MailKit;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Services;

public interface IEmailSender
{
    Task SendEmailAsync(
        string recipientEmail,
        string subject,
        string htmlMessage);
}

public class EmailSender : IEmailSender
{
    private readonly EmailSettings _settings;
    private readonly IConfiguration _configuration;

    public EmailSender(
        IOptions<EmailSettings> settings,
        IConfiguration configuration)
    {
        _settings = settings.Value;
        _configuration = configuration;
    }

    public async Task SendEmailAsync(
        string recipientEmail,
        string subject,
        string htmlMessage)
    {
        string appPassword =
            _configuration["EmailSettings:AppPassword"]
            ?? throw new InvalidOperationException(
                "Gmail App Password is missing from User Secrets.");

        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(
            _settings.SenderName,
            _settings.SenderEmail));

        message.To.Add(MailboxAddress.Parse(recipientEmail));

        message.Subject = subject;

        message.Body = new BodyBuilder
        {
            HtmlBody = htmlMessage
        }.ToMessageBody();

        using var smtpClient = new MailKit.Net.Smtp.SmtpClient();

        await smtpClient.ConnectAsync(
    _settings.SmtpServer,
    _settings.SmtpPort,
    SecureSocketOptions.SslOnConnect);

        await smtpClient.AuthenticateAsync(
            _settings.SenderEmail,
            appPassword);

        await smtpClient.SendAsync(message);

        await smtpClient.DisconnectAsync(true);
    }
}
