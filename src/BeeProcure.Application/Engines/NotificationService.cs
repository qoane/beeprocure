using BeeProcure.Application.Abstractions;
using BeeProcure.Domain.Configuration;
using BeeProcure.Domain.Notifications;

namespace BeeProcure.Application.Engines;

/// <summary>
/// Template-driven notifications. Templates are data ({{token}} placeholders),
/// so wording changes are configuration. Every send - success or failure - is
/// written to the notification log for the audit story.
/// </summary>
public class NotificationService(
    IRepository<NotificationTemplate> templates,
    IRepository<NotificationLog> log,
    IEmailSender email,
    ISmsSender sms)
{
    public async Task SendAsync(
        string templateKey,
        string? recipientEmail,
        string? recipientPhone,
        IDictionary<string, string> tokens,
        CancellationToken ct = default)
    {
        var matches = await templates.ListAsync(t => t.Key == templateKey && t.IsActive, ct);
        foreach (var template in matches)
        {
            var body = Render(template.Body, tokens);
            var subject = Render(template.Subject, tokens);

            if (template.Channel == NotificationChannel.Email && !string.IsNullOrWhiteSpace(recipientEmail))
                await Dispatch(template, recipientEmail!, subject, body,
                    () => email.SendAsync(recipientEmail!, subject, body, ct), ct);

            if (template.Channel == NotificationChannel.Sms && !string.IsNullOrWhiteSpace(recipientPhone))
                await Dispatch(template, recipientPhone!, "", body,
                    () => sms.SendAsync(recipientPhone!, body, ct), ct);
        }
        await log.SaveChangesAsync(ct);
    }

    private async Task Dispatch(NotificationTemplate t, string recipient, string subject, string body,
        Func<Task> send, CancellationToken ct)
    {
        var entry = new NotificationLog
        {
            Channel = t.Channel, Recipient = recipient, TemplateKey = t.Key,
            Subject = subject, Body = body
        };
        try { await send(); }
        catch (Exception ex) { entry.Status = "Failed"; entry.Error = ex.Message; }
        await log.AddAsync(entry, ct);
    }

    private static string Render(string template, IDictionary<string, string> tokens)
    {
        foreach (var (key, value) in tokens)
            template = template.Replace("{{" + key + "}}", value, StringComparison.OrdinalIgnoreCase);
        return template;
    }
}
