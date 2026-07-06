using BeeProcure.Application.Abstractions;
using BeeProcure.Application.Dtos;
using BeeProcure.Domain.Configuration;
using Microsoft.AspNetCore.Mvc;

namespace BeeProcure.Api.Controllers;

/// <summary>Configuration surface: rules, templates and forms are data.</summary>
[ApiController]
[Route("api/admin")]
public class AdminController(
    IRepository<ApprovalRule> rules,
    IRepository<NotificationTemplate> templates,
    IRepository<FormDefinition> forms,
    IAuditService audit) : ControllerBase
{
    // ----- Approval rules (the live threshold demo) -----
    [HttpGet("rules")]
    public async Task<IActionResult> ListRules() => Ok(await rules.ListAsync());

    [HttpPut("rules/{id:guid}")]
    public async Task<IActionResult> UpdateRule(Guid id, UpsertRuleDto dto)
    {
        var rule = await rules.GetAsync(id);
        if (rule is null) return NotFound();
        rule.Name = dto.Name; rule.EntityType = dto.EntityType; rule.Field = dto.Field;
        rule.Operator = Enum.Parse<RuleOperator>(dto.Operator, true);
        rule.Value = dto.Value; rule.RequiredRole = dto.RequiredRole; rule.StepOrder = dto.StepOrder;
        rule.EscalationHours = dto.EscalationHours; rule.EscalationRole = dto.EscalationRole;
        rule.IsActive = dto.IsActive; rule.UpdatedAt = DateTimeOffset.UtcNow;
        await rules.UpdateAsync(rule);
        await rules.SaveChangesAsync();
        await audit.LogAsync("Config.RuleChanged", nameof(ApprovalRule), id,
            $"'{rule.Name}' now: {rule.Field} {rule.Operator} {rule.Value} -> {rule.RequiredRole}");
        return Ok(rule);
    }

    [HttpPost("rules")]
    public async Task<IActionResult> CreateRule(UpsertRuleDto dto)
    {
        var rule = new ApprovalRule
        {
            Name = dto.Name, EntityType = dto.EntityType, Field = dto.Field,
            Operator = Enum.Parse<RuleOperator>(dto.Operator, true), Value = dto.Value,
            RequiredRole = dto.RequiredRole, StepOrder = dto.StepOrder,
            EscalationHours = dto.EscalationHours, EscalationRole = dto.EscalationRole, IsActive = dto.IsActive
        };
        await rules.AddAsync(rule);
        await rules.SaveChangesAsync();
        await audit.LogAsync("Config.RuleCreated", nameof(ApprovalRule), rule.Id, rule.Name);
        return Ok(rule);
    }

    // ----- Notification templates (live wording-change demo) -----
    [HttpGet("templates")]
    public async Task<IActionResult> ListTemplates() => Ok(await templates.ListAsync());

    [HttpPut("templates/{id:guid}")]
    public async Task<IActionResult> UpdateTemplate(Guid id, UpsertTemplateDto dto)
    {
        var t = await templates.GetAsync(id);
        if (t is null) return NotFound();
        t.Subject = dto.Subject; t.Body = dto.Body; t.IsActive = dto.IsActive;
        t.UpdatedAt = DateTimeOffset.UtcNow;
        await templates.UpdateAsync(t);
        await templates.SaveChangesAsync();
        await audit.LogAsync("Config.TemplateChanged", nameof(NotificationTemplate), id, t.Key);
        return Ok(t);
    }

    // ----- Dynamic forms (the "add a field live" demo) -----
    [HttpGet("forms")]
    public async Task<IActionResult> ListForms() => Ok(await forms.ListAsync());

    [HttpPut("forms/{name}")]
    public async Task<IActionResult> UpdateForm(string name, UpsertFormDto dto)
    {
        var list = await forms.ListAsync(f => f.Name == name);
        var form = list.OrderByDescending(f => f.Version).FirstOrDefault();
        if (form is null) return NotFound();
        form.Markup = dto.Markup; form.Version += 1; form.UpdatedAt = DateTimeOffset.UtcNow;
        await forms.UpdateAsync(form);
        await forms.SaveChangesAsync();
        await audit.LogAsync("Config.FormChanged", nameof(FormDefinition), form.Id,
            $"{form.Name} -> v{form.Version}");
        return Ok(form);
    }
}
