using System.Net.Http.Json;
using BeeProcure.Application.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BeeProcure.Infrastructure.Notifications;

/// <summary>
/// Generic HTTP SMS gateway client. Works with most aggregator APIs
/// (configure URL, ApiKey and SenderId under Notifications:Sms:Http).
/// For Lesotho, point this at your Vodacom/Econet aggregator endpoint.
/// </summary>
public class HttpSmsSender(IHttpClientFactory httpFactory, IConfiguration config) : ISmsSender
{
    public async Task SendAsync(string toPhone, string message, CancellationToken ct = default)
    {
        var s = config.GetSection("Notifications:Sms:Http");
        var client = httpFactory.CreateClient("sms");
        var request = new HttpRequestMessage(HttpMethod.Post, s["Url"]);
        if (!string.IsNullOrEmpty(s["ApiKey"]))
            request.Headers.TryAddWithoutValidation("Authorization", $"Bearer {s["ApiKey"]}");
        request.Content = JsonContent.Create(new { to = toPhone, from = s["SenderId"], text = message });
        var response = await client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }
}

/// <summary>Console delivery for development and offline demos.</summary>
public class ConsoleSmsSender(ILogger<ConsoleSmsSender> logger) : ISmsSender
{
    public Task SendAsync(string toPhone, string message, CancellationToken ct = default)
    {
        logger.LogInformation("SMS -> {To} | {Message}", toPhone, message);
        return Task.CompletedTask;
    }
}
