namespace BeeProcure.Application.Abstractions;

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}

public interface ISmsSender
{
    Task SendAsync(string toPhone, string message, CancellationToken ct = default);
}
