using System.Net.Http.Headers;
using System.Net.Http.Json;
using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Transport;

public sealed class WebhookTransport : AbstractTransport
{
    private static readonly HttpClient SharedHttp = new(new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2)
    });

    private readonly string _endpointUrl;
    private readonly string? _bearerToken;
    private readonly HttpClient _httpClient;
    private readonly Func<IMessage, object>? _payloadFactory;

    public WebhookTransport(
        string endpointUrl,
        string? bearerToken = null,
        HttpClient? httpClient = null,
        Func<IMessage, object>? payloadFactory = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(endpointUrl);
        _endpointUrl = endpointUrl;
        _bearerToken = bearerToken;
        _httpClient = httpClient ?? SharedHttp;
        _payloadFactory = payloadFactory;
    }

    public override string Name => _endpointUrl;

    public override bool Supports(IMessage message) => message is ChatMessage or PushMessage or SmsMessage;

    protected override async Task<SentMessage?> DoSendAsync(IMessage message, CancellationToken cancellationToken)
    {
        var payload = _payloadFactory is not null
            ? _payloadFactory(message)
            : BuildDefaultPayload(message);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, _endpointUrl)
            {
                Content = JsonContent.Create(payload)
            };

            if (!string.IsNullOrWhiteSpace(_bearerToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _bearerToken);
            }

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new TransportException(
                    $"Unable to post notification to webhook \"{_endpointUrl}\" (HTTP {(int)response.StatusCode}): {body}",
                    message,
                    (int)response.StatusCode);
            }

            var messageId = response.Headers.TryGetValues("X-Message-Id", out var ids)
                ? ids.FirstOrDefault()
                : null;

            return new SentMessage(message, Name, messageId);
        }
        catch (TransportException)
        {
            throw;
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TransportException($"Timed out posting notification to webhook \"{_endpointUrl}\": {ex.Message}", message, innerException: ex);
        }
        catch (HttpRequestException ex)
        {
            throw new TransportException($"Unable to post notification to webhook \"{_endpointUrl}\": {ex.Message}", message, innerException: ex);
        }
    }

    private static object BuildDefaultPayload(IMessage message) => message switch
    {
        SmsMessage sms => new { to = sms.Phone, from = sms.From, text = sms.Subject, content = sms.Subject },
        PushMessage push => new { title = push.Subject, body = push.Content, text = push.Subject },
        _ => new { text = message.Subject, content = message.Subject }
    };
}
