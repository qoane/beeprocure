using BeeProcure.Domain.Common;

namespace BeeProcure.Domain.Configuration;

public class NotificationTemplate : BaseEntity
{
    public string Key { get; set; } = default!;           // e.g. "TenderPublished"
    public NotificationChannel Channel { get; set; }
    public string Subject { get; set; } = "";             // email only
    public string Body { get; set; } = default!;          // supports {{token}} placeholders
    public bool IsActive { get; set; } = true;
}

public enum NotificationChannel { Email = 1, Sms = 2 }
