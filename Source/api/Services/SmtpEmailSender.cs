using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Tanuki.AcademicPerformance.WebAPI.API;
using Tanuki.AcademicPerformance.WebAPI.Models.Services;
using Tanuki.AcademicPerformance.WebAPI.Providers;
using SmtpSettings = Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings.Smtp;

namespace Tanuki.AcademicPerformance.WebAPI.Services;

public sealed class SmtpEmailSender(
    AppSettings appSettings,
    ILogger<SmtpEmailSender> logger
) : IEmailSender
{
    private readonly SmtpSettings smtp = appSettings.Smtp;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        MimeMessage mimeMessage = new();

        mimeMessage.From.Add(new MailboxAddress(smtp.FromName, smtp.FromAddress));
        mimeMessage.To.Add(MailboxAddress.Parse(message.To));
        mimeMessage.Subject = message.Subject;

        BodyBuilder bodyBuilder = new()
        {
            HtmlBody = message.Body
        };

        mimeMessage.Body = bodyBuilder.ToMessageBody();

        using SmtpClient client = new();

        SecureSocketOptions socketOptions = smtp.UseSsl
            ? (smtp.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls)
            : SecureSocketOptions.None;

        await client.ConnectAsync(smtp.Host, smtp.Port, socketOptions, cancellationToken);

        if (!string.IsNullOrEmpty(smtp.Username))
            await client.AuthenticateAsync(smtp.Username, smtp.Password, cancellationToken);

        await client.SendAsync(mimeMessage, cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);

        if (logger.IsEnabled(LogLevel.Debug))
            logger.LogDebug("Email отправлен: To={To}, Subject='{Subject}'", message.To, message.Subject);
    }
}
