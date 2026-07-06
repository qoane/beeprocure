using BeeProcure.Application.Abstractions;
using BeeProcure.Domain.Auditing;
using BeeProcure.Domain.Notifications;
using Microsoft.AspNetCore.Mvc;

namespace BeeProcure.Api.Controllers;

/// <summary>Read-only surface for the auditor persona: audit trail + notification log.</summary>
[ApiController]
[Route("api")]
public class OversightController(
    IRepository<AuditLog> audit,
    IRepository<NotificationLog> notifications) : ControllerBase
{
    [HttpGet("audit")]
    public async Task<IActionResult> AuditTrail()
    {
        var entries = await audit.ListAsync();
        return Ok(entries.OrderByDescending(a => a.Timestamp)
            .Select(a => new { a.Timestamp, a.Actor, a.ActorRole, a.Action, a.EntityType, a.EntityId, a.Details }));
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> NotificationLog()
    {
        var entries = await notifications.ListAsync();
        return Ok(entries.OrderByDescending(n => n.SentAt)
            .Select(n => new { n.SentAt, Channel = n.Channel.ToString(), n.Recipient, n.TemplateKey, n.Subject, n.Body, n.Status, n.Error }));
    }
}
