namespace BeeProcure.Application.Dtos;

public record CreateRequisitionDto(
    string Title, string Department, string Justification,
    decimal TotalAmount, string BudgetLine, string? DataJson);

public record ActionTaskDto(string? Comments);

public record RegisterSupplierDto(
    string CompanyName, string RegistrationNumber, string TaxNumber,
    string ContactEmail, string ContactPhone, string? ProfileJson);

public record CreateTenderDto(
    string Title, string Description, string Method, DateTimeOffset ClosesAt);

public record SubmitBidDto(Guid SupplierId, decimal Amount, string? TechnicalResponse);

public record UpsertRuleDto(
    string Name, string EntityType, string Field, string Operator,
    decimal Value, string RequiredRole, int StepOrder,
    int EscalationHours, string? EscalationRole, bool IsActive);

public record UpsertTemplateDto(string Key, string Channel, string Subject, string Body, bool IsActive);

public record UpsertFormDto(string Name, string Module, string Markup);
