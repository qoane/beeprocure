using System.Net;
using System.Net.Mail;
using BeeProcure.Application.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BeeProcure.Infrastructure.Notifications;

/// <summary>Real SMTP delivery (configure Notifications:Email in appsettings).</summary>
public class SmtpEmailSender(IConfiguration config) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        var s = config.GetSection("Notifications:Email:Smtp");
        using var client = new SmtpClient(s["Host"]!, int.Parse(s["Port"] ?? "587"))
        {
            EnableSsl = bool.Parse(s["UseSsl"] ?? "true"),
            Credentials = new NetworkCredential(s["User"], s["Password"])
        };
        using var msg = new MailMessage(s["From"]!, to, subject, body);
        await client.SendMailAsync(msg, ct);
    }
}

/// <summary>Console delivery for development and offline demos.</summary>
public class ConsoleEmailSender(ILogger<ConsoleEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        logger.LogInformation("EMAIL -> {To} | {Subject} | {Body}", to, subject, body);
        return Task.CompletedTask;
    }
}
