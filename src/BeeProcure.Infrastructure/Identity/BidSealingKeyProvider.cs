using System.Security.Cryptography;
using BeeProcure.Application.Services;
using Microsoft.Extensions.Configuration;

namespace BeeProcure.Infrastructure.Identity;

/// <summary>
/// AES-256 key for sealing bids. Configure Security:BidSealingKey (base64,
/// 32 bytes) and store it in a vault in production; falls back to an
/// ephemeral key for local runs.
/// </summary>
public class BidSealingKeyProvider : IBidSealingKeyProvider
{
    public byte[] Key { get; }
    public BidSealingKeyProvider(IConfiguration config)
    {
        var configured = config["Security:BidSealingKey"];
        Key = string.IsNullOrEmpty(configured)
            ? RandomNumberGenerator.GetBytes(32)
            : Convert.FromBase64String(configured);
    }
}
