using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Orchestra.Component.Broadcast.Exception;
using Orchestra.Contracts.Broadcast;

namespace Orchestra.Component.Broadcast.Jwt;

public sealed class JwtTokenFactory : ITokenFactory
{
    private readonly byte[] _secretKey;
    private readonly TimeSpan? _defaultTtl;
    private readonly TimeProvider _timeProvider;

    public JwtTokenFactory(string secret, TimeSpan? defaultTtl = null, TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidArgumentException("JWT secret cannot be null or empty.");

        if (defaultTtl is { Ticks: <= 0 })
            throw new InvalidArgumentException("Default JWT TTL must be positive.");

        _secretKey = Encoding.UTF8.GetBytes(secret);
        _defaultTtl = defaultTtl;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public string Create(
        IReadOnlyList<string>? subscribe = null,
        IReadOnlyList<string>? publish = null,
        IReadOnlyDictionary<string, object?>? additionalClaims = null)
    {
        var now = _timeProvider.GetUtcNow();
        var payload = new Dictionary<string, object?>(StringComparer.Ordinal);

        if (additionalClaims is not null)
        {
            foreach (var (key, value) in additionalClaims)
            {
                if (!string.IsNullOrWhiteSpace(key) &&
                    !string.Equals(key, BroadcastConstants.JwtClaimNamespace, StringComparison.Ordinal))
                {
                    payload[key] = value;
                }
            }
        }

        payload.TryAdd("iat", now.ToUnixTimeSeconds());

        if (_defaultTtl is { } ttl && !payload.ContainsKey("exp"))
            payload["exp"] = now.Add(ttl).ToUnixTimeSeconds();

        var broadcastClaim = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (subscribe is not null)
            broadcastClaim["subscribe"] = subscribe;
        if (publish is not null)
            broadcastClaim["publish"] = publish;

        payload[BroadcastConstants.JwtClaimNamespace] = broadcastClaim;

        var headerJson = """{"alg":"HS256","typ":"JWT"}""";
        var payloadJson = JsonSerializer.Serialize(payload);

        var headerEncoded = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        var payloadEncoded = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        var signingInput = $"{headerEncoded}.{payloadEncoded}";

        var signature = ComputeHmacSha256(signingInput);
        var signatureEncoded = Base64UrlEncode(signature);

        return $"{signingInput}.{signatureEncoded}";
    }

    public bool TryValidate(string? jwt, out BroadcastClaims? claims)
    {
        claims = null;
        if (string.IsNullOrWhiteSpace(jwt))
            return false;

        var parts = jwt.Split('.');
        if (parts.Length != 3)
            return false;

        byte[] headerBytes;
        byte[] payloadBytes;
        byte[] providedSignature;
        try
        {
            headerBytes = Base64UrlDecode(parts[0]);
            payloadBytes = Base64UrlDecode(parts[1]);
            providedSignature = Base64UrlDecode(parts[2]);
        }
        catch
        {
            return false;
        }

        var expectedSignature = ComputeHmacSha256($"{parts[0]}.{parts[1]}");
        if (!CryptographicOperations.FixedTimeEquals(providedSignature, expectedSignature))
            return false;

        try
        {
            using var headerDoc = JsonDocument.Parse(headerBytes);
            if (!headerDoc.RootElement.TryGetProperty("alg", out var algProp) ||
                !string.Equals(algProp.GetString(), "HS256", StringComparison.Ordinal))
            {
                return false;
            }

            using var payloadDoc = JsonDocument.Parse(payloadBytes);
            var root = payloadDoc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return false;

            var now = _timeProvider.GetUtcNow();
            DateTimeOffset? expiresAt = null;
            DateTimeOffset? notBefore = null;
            DateTimeOffset? issuedAt = null;

            if (TryReadUnixTimestamp(root, "exp", out var exp))
            {
                expiresAt = exp;
                if (now >= exp)
                    return false;
            }

            if (TryReadUnixTimestamp(root, "nbf", out var nbf))
            {
                notBefore = nbf;
                if (now < nbf)
                    return false;
            }

            if (TryReadUnixTimestamp(root, "iat", out var iat))
                issuedAt = iat;

            var subscribe = Array.Empty<string>();
            var publish = Array.Empty<string>();

            if (root.TryGetProperty(BroadcastConstants.JwtClaimNamespace, out var broadcastEl) &&
                broadcastEl.ValueKind == JsonValueKind.Object)
            {
                subscribe = ReadStringArray(broadcastEl, "subscribe");
                publish = ReadStringArray(broadcastEl, "publish");
            }

            claims = new BroadcastClaims(subscribe, publish, expiresAt, notBefore, issuedAt);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private byte[] ComputeHmacSha256(string input)
    {
        return HMACSHA256.HashData(_secretKey, Encoding.UTF8.GetBytes(input));
    }

    private static bool TryReadUnixTimestamp(JsonElement root, string propertyName, out DateTimeOffset timestamp)
    {
        timestamp = default;
        if (!root.TryGetProperty(propertyName, out var prop))
            return false;

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt64(out var seconds))
        {
            timestamp = DateTimeOffset.FromUnixTimeSeconds(seconds);
            return true;
        }

        if (prop.ValueKind == JsonValueKind.String &&
            long.TryParse(prop.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedSeconds))
        {
            timestamp = DateTimeOffset.FromUnixTimeSeconds(parsedSeconds);
            return true;
        }

        return false;
    }

    private static string[] ReadStringArray(JsonElement obj, string propertyName)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.Array)
            return [];

        var list = new List<string>(prop.GetArrayLength());
        foreach (var item in prop.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                var value = item.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                    list.Add(value);
            }
        }

        return [.. list];
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input
            .Replace('-', '+')
            .Replace('_', '/');

        var remainder = padded.Length % 4;
        if (remainder == 2)
            padded += "==";
        else if (remainder == 3)
            padded += "=";
        else if (remainder == 1)
            throw new FormatException("Invalid Base64Url length.");

        return Convert.FromBase64String(padded);
    }
}
