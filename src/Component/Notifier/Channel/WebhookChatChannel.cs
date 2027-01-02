using System.Net.Http.Json;
using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Channel;

public class WebhookChatChannel(
    string? webhookUrl = null,
    HttpClient? httpClient = null,
    Action<string>? logger = null,
    Func<Notification, IRecipient, object>? payloadFactory = null) : INotificationChannel
{
    private static readonly HttpClient SharedHttp = new(new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2)
    });

    public string Name => NotifierConstants.ChatChannelName;

    public async Task SendAsync(Notification notification, IRecipient recipient, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(recipient);

        var formatted = $"*[{notification.Importance.ToUpperInvariant()}] {notification.Subject}*\n{notification.Content}";

        if (string.IsNullOrWhiteSpace(webhookUrl))
        {
            var target = recipient is IEmailRecipient email ? email.Email : recipient.ToString();
            (logger ?? Console.WriteLine)($"[Notifier:chat] To: {target} | {notification.Subject}: {notification.Content}");
            return;
        }

        try
        {
            var client = httpClient ?? SharedHttp;
            var payload = payloadFactory is not null
                ? payloadFactory(notification, recipient)
                : new { text = formatted, content = formatted };

            using var response = await client.PostAsJsonAsync(webhookUrl, payload, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new NotifierTransportException(
                    $"Failed to deliver chat notification to webhook (HTTP {(int)response.StatusCode}): {body}",
                    statusCode: (int)response.StatusCode);
            }
        }
        catch (NotifierTransportException)
        {
            throw;
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new NotifierTransportException($"Timed out delivering chat notification to webhook: {ex.Message}", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new NotifierTransportException($"Failed to deliver chat notification to webhook: {ex.Message}", ex);
        }
    }
}
