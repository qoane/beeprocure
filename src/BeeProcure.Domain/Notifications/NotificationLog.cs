using BeeProcure.Domain.Common;
using BeeProcure.Domain.Configuration;

namespace BeeProcure.Domain.Notifications;

public class NotificationLog : BaseEntity
{
    public NotificationChannel Channel { get; set; }
    public string Recipient { get; set; } = default!;
    public string TemplateKey { get; set; } = default!;
    public string Subject { get; set; } = "";
    public string Body { get; set; } = default!;
    public string Status { get; set; } = "Sent";          // Sent | Failed
    public string? Error { get; set; }
    public DateTimeOffset SentAt { get; set; } = DateTimeOffset.UtcNow;
}
