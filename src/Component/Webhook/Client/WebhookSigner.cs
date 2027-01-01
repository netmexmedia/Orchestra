using System.Security.Cryptography;
using System.Text;

namespace Orchestra.Component.Webhook.Client;

public static class WebhookSigner
{
    public static string ComputeHexDigest(string rawBody, string secret)
    {
        ArgumentException.ThrowIfNullOrEmpty(secret);

        var hash = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secret),
            Encoding.UTF8.GetBytes(rawBody ?? string.Empty));

        return Convert.ToHexStringLower(hash);
    }

    public static string ComputeHubSignature256(string rawBody, string secret)
        => $"{WebhookConstants.Sha256Prefix}{ComputeHexDigest(rawBody, secret)}";
}