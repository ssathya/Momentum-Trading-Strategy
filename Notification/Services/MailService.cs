using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Notification.Models;

namespace Notification.Services;

internal class MailService(MailSettings mailSettings)
{
    private readonly MailSettings mailSettings = mailSettings;

    public async Task<string> SendEmailAsync(MailRequest mailRequest)
    {
        string host = Required(mailSettings.Host, nameof(mailSettings.Host));
        string senderAddress = Required(mailSettings.Mail, nameof(mailSettings.Mail));
        string username = Required(mailSettings.Username, nameof(mailSettings.Username));
        string password = Required(mailSettings.Password, nameof(mailSettings.Password));
        string toEmail = Required(mailRequest.ToEmail, nameof(mailRequest.ToEmail));

        var email = new MimeMessage();
        email.From.Add(new MailboxAddress(mailSettings.DisplayName, senderAddress));
        email.To.Add(MailboxAddress.Parse(toEmail));
        email.Subject = mailRequest.Subject ?? string.Empty;
        var builder = new BodyBuilder
        {
            HtmlBody = mailRequest.Body ?? string.Empty
        };
        email.Body = builder.ToMessageBody();

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(host, mailSettings.Port, SecureSocketOptions.StartTls);
        await smtp.AuthenticateAsync(username, password);
        SendResult sendResult = await IMailTransportExtensions.SendAsync(smtp, email);
        await smtp.DisconnectAsync(true);
        return sendResult.ResponseText;
    }

    private static string Required(string? value, string settingName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException($"Mail setting '{settingName}' is missing or empty.")
            : value;
}
