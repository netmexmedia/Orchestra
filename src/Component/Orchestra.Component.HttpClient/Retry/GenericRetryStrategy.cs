using System.Globalization;
using Orchestra.Component.HttpClient.Exception;
using Orchestra.Contracts.HttpClient;
using Orchestra.Contracts.HttpClient.Exception;

namespace Orchestra.Component.HttpClient.Retry;

public sealed class GenericRetryStrategy : IRetryStrategy
{
    public static readonly IReadOnlySet<int> DefaultRetryStatusCodes = new HashSet<int>
    {
        408, // Request Timeout
        425, // Too Early
        429, // Too Many Requests
        500, // Internal Server Error
        502, // Bad Gateway
        503, // Service Unavailable
        504, // Gateway Timeout
    };

    public static readonly IReadOnlySet<string> DefaultIdempotentMethods = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "GET", "HEAD", "PUT", "DELETE", "OPTIONS", "TRACE"
    };

    private readonly IReadOnlySet<int> _statusCodes;
    private readonly IReadOnlySet<string> _methods;
    private readonly TimeSpan _delay;
    private readonly double _multiplier;
    private readonly TimeSpan _maxDelay;
    private readonly double _jitter;
    private readonly bool _respectRetryAfter;

    public GenericRetryStrategy(
        IEnumerable<int>? statusCodes = null,
        TimeSpan? delay = null,
        double multiplier = 2.0,
        TimeSpan? maxDelay = null,
        double jitter = 0.1,
        IEnumerable<string>? methods = null,
        bool respectRetryAfter = true)
    {
        if (multiplier < 1.0)
        {
            throw new InvalidArgumentException("Multiplier must be >= 1.0.", nameof(multiplier));
        }
        if (jitter is < 0.0 or > 1.0)
        {
            throw new InvalidArgumentException("Jitter must be between 0.0 and 1.0.", nameof(jitter));
        }

        _statusCodes = statusCodes is not null ? new HashSet<int>(statusCodes) : DefaultRetryStatusCodes;
        _methods = methods is not null ? new HashSet<string>(methods, StringComparer.OrdinalIgnoreCase) : DefaultIdempotentMethods;
        _delay = delay ?? TimeSpan.FromSeconds(1);
        _multiplier = multiplier;
        _maxDelay = maxDelay ?? TimeSpan.FromSeconds(30);
        _jitter = jitter;
        _respectRetryAfter = respectRetryAfter;
    }

    public bool ShouldRetry(
        string method,
        string url,
        HttpClientOptions? options,
        int retryCount,
        int? statusCode,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? responseHeaders,
        System.Exception? exception)
    {
        if (!_methods.Contains(method))
        {
            return false;
        }

        if (exception is ITransportException)
        {
            return true;
        }

        if (statusCode.HasValue && _statusCodes.Contains(statusCode.Value))
        {
            return true;
        }

        return false;
    }

    public TimeSpan GetDelay(
        int retryCount,
        int? statusCode,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? responseHeaders)
    {
        if (_respectRetryAfter &&
            responseHeaders is not null &&
            responseHeaders.TryGetValue("retry-after", out var values) &&
            values.Count > 0 &&
            TryParseRetryAfter(values[0], out var retryAfterDelay))
        {
            return retryAfterDelay <= _maxDelay ? retryAfterDelay : _maxDelay;
        }

        var exponent = Math.Max(0, retryCount - 1);
        var rawMs = _delay.TotalMilliseconds * Math.Pow(_multiplier, exponent);
        if (double.IsNaN(rawMs) || double.IsInfinity(rawMs) || rawMs > _maxDelay.TotalMilliseconds)
        {
            rawMs = _maxDelay.TotalMilliseconds;
        }

        if (_jitter > 0.0 && rawMs > 0.0)
        {
            var offset = (Random.Shared.NextDouble() * 2.0 - 1.0) * _jitter * rawMs;
            rawMs = Math.Clamp(rawMs + offset, 0.0, _maxDelay.TotalMilliseconds);
        }

        return TimeSpan.FromMilliseconds(rawMs);
    }

    private static bool TryParseRetryAfter(string headerValue, out TimeSpan delay)
    {
        var trimmed = headerValue.Trim();
        if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds))
        {
            delay = seconds <= 0 ? TimeSpan.Zero : TimeSpan.FromSeconds(seconds);
            return true;
        }

        if (DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
        {
            var diff = date - DateTimeOffset.UtcNow;
            delay = diff <= TimeSpan.Zero ? TimeSpan.Zero : diff;
            return true;
        }

        delay = TimeSpan.Zero;
        return false;
    }
}
