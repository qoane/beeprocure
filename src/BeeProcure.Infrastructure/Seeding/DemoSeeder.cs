using Microsoft.Extensions.DependencyInjection;
using BeeProcure.Application.Abstractions;
using BeeProcure.Domain.Configuration;
using BeeProcure.Domain.Suppliers;

namespace BeeProcure.Infrastructure.Seeding;

/// <summary>
/// Idempotent demo seed: LCA-flavored suppliers, the approval-rule set,
/// notification templates, and the dynamic form definitions. Re-run any time
/// to reset the demo world.
/// </summary>
public static class DemoSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var rules = services.GetRequiredService<IRepository<ApprovalRule>>();
        var templates = services.GetRequiredService<IRepository<NotificationTemplate>>();
        var forms = services.GetRequiredService<IRepository<FormDefinition>>();
        var suppliers = services.GetRequiredService<IRepository<Supplier>>();

        if ((await rules.ListAsync()).Count > 0) return; // already seeded

        // --- Approval rules: the live-demo threshold set ---
        await rules.AddAsync(new ApprovalRule
        {
            Name = "Manager approval for all requisitions",
            EntityType = "Requisition", Operator = RuleOperator.GreaterThan, Value = 0,
            RequiredRole = "LineManager", StepOrder = 1, EscalationHours = 24, EscalationRole = "ProcurementManager"
        });
        await rules.AddAsync(new ApprovalRule
        {
            Name = "Procurement Manager approval above M10,000",
            EntityType = "Requisition", Operator = RuleOperator.GreaterThanOrEqual, Value = 10_000,
            RequiredRole = "ProcurementManager", StepOrder = 2, EscalationHours = 48
        });
        await rules.AddAsync(new ApprovalRule
        {
            Name = "CFO approval above M50,000",
            EntityType = "Requisition", Operator = RuleOperator.GreaterThanOrEqual, Value = 50_000,
            RequiredRole = "CFO", StepOrder = 3, EscalationHours = 48
        });

        // --- Notification templates (email + sms variants) ---
        var t = new (string Key, NotificationChannel Ch, string Subject, string Body)[]
        {
            ("SupplierRegistered", NotificationChannel.Email, "Registration received - {{CompanyName}}",
             "Dear {{CompanyName}}, your supplier registration has been received by the Lesotho Communications Authority and is pending verification."),
            ("SupplierRegistered", NotificationChannel.Sms, "",
             "LCA: {{CompanyName}} registration received. You will be notified once verification is complete."),
            ("SupplierApproved", NotificationChannel.Email, "Supplier verification approved",
             "Dear {{CompanyName}}, your registration has been verified. You may now participate in LCA procurement opportunities."),
            ("SupplierApproved", NotificationChannel.Sms, "",
             "LCA: {{CompanyName}} has been verified as a supplier. Kea leboha."),
            ("SupplierRejected", NotificationChannel.Email, "Supplier verification outcome",
             "Dear {{CompanyName}}, your registration could not be verified. Please review your submitted documents and resubmit."),
            ("TenderPublished", NotificationChannel.Email, "New tender: {{Reference}} - {{Title}}",
             "Dear {{CompanyName}}, LCA has published tender {{Reference}} ({{Title}}). Submissions close {{ClosesAt}}. Log in to the supplier portal to participate."),
            ("TenderPublished", NotificationChannel.Sms, "",
             "LCA tender {{Reference}}: {{Title}}. Closes {{ClosesAt}}. Visit the supplier portal to bid."),
            ("BidReceived", NotificationChannel.Email, "Bid received for {{Reference}}",
             "Dear {{CompanyName}}, your sealed bid for {{Reference}} was received at {{SubmittedAt}}. It will remain sealed until the controlled bid opening."),
            ("BidReceived", NotificationChannel.Sms, "",
             "LCA: sealed bid for {{Reference}} received {{SubmittedAt}}. Reference kept for your records."),
            ("TaskAssigned", NotificationChannel.Email, "Approval required: {{Reference}}",
             "A {{Role}} approval is required for {{Reference}} - {{Title}} (M{{Amount}}). Please action it in your work queue."),
            ("RequisitionApproved", NotificationChannel.Email, "{{Reference}} approved",
             "Requisition {{Reference}} ({{Title}}) has completed its approval workflow and is now approved."),
            ("RequisitionRejected", NotificationChannel.Email, "{{Reference}} rejected",
             "Requisition {{Reference}} ({{Title}}) was rejected during approval. See workflow comments for details.")
        };
        foreach (var (key, ch, subject, body) in t)
            await templates.AddAsync(new NotificationTemplate { Key = key, Channel = ch, Subject = subject, Body = body });

        // --- Dynamic form definitions (the Shesha-style markup the UI renders) ---
        await forms.AddAsync(new FormDefinition
        {
            Name = "supplier-registration", Module = "Suppliers",
            Markup = """
            {"components":[
              {"type":"text","name":"companyName","label":"Company Name","required":true},
              {"type":"text","name":"registrationNumber","label":"Company Registration Number","required":true},
              {"type":"text","name":"taxNumber","label":"Tax Clearance Number","required":true},
              {"type":"text","name":"contactEmail","label":"Contact Email","required":true},
              {"type":"text","name":"contactPhone","label":"Contact Phone (e.g. +266...)","required":true},
              {"type":"select","name":"category","label":"Supplier Category","required":true,
               "options":["ICT Equipment","Professional Services","Construction","Office Supplies","Other"]}
            ]}
            """
        });
        await forms.AddAsync(new FormDefinition
        {
            Name = "requisition-create", Module = "Requisitions",
            Markup = """
            {"components":[
              {"type":"text","name":"title","label":"Title","required":true},
              {"type":"select","name":"department","label":"Department","required":true,
               "options":["ICT","Finance","Legal","Consumer Affairs","Engineering"]},
              {"type":"number","name":"totalAmount","label":"Estimated Amount (Maloti)","required":true},
              {"type":"text","name":"budgetLine","label":"Budget Line","required":true},
              {"type":"textarea","name":"justification","label":"Business Justification","required":true}
            ]}
            """
        });

        // --- Demo suppliers ---
        var demoSuppliers = new[]
        {
            ("Khotso Technologies (Pty) Ltd", "RC-2019-0142", "TAX-88231", "bids@khotsotech.co.ls", "+26658000001"),
            ("Maluti Office Solutions", "RC-2015-0873", "TAX-55102", "tenders@malutioffice.co.ls", "+26658000002"),
            ("Thaba Bosiu ICT Services", "RC-2021-0311", "TAX-90417", "info@tbict.co.ls", "+26658000003")
        };
        foreach (var (name, reg, tax, mail, phone) in demoSuppliers)
            await suppliers.AddAsync(new Supplier
            {
                CompanyName = name, RegistrationNumber = reg, TaxNumber = tax,
                ContactEmail = mail, ContactPhone = phone, Status = SupplierStatus.Active
            });

        await rules.SaveChangesAsync();
    }
}
