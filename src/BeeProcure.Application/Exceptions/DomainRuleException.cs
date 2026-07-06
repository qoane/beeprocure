namespace BeeProcure.Application.Exceptions;

/// <summary>Thrown when a business rule blocks an operation. Maps to HTTP 409/403.</summary>
public class DomainRuleException(string message) : Exception(message);

public class SealedBidException(string message) : DomainRuleException(message);
