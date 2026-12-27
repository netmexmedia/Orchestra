using System.Net.Http.Json;
using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Channel;

public class WebhookChatChannel(
    string? webhookUrl = null,
    HttpClient? httpClient = null,
    Action<string>? logger = null) : INotificationChannel
{
    private static readonly HttpClient SharedHttp = new();

    public string Name => NotifierConstants.ChatChannelName;

    public async Task SendAsync(Notification notification, Recipient recipient, CancellationToken cancellationToken = default)
    {
        var formatted = $"*[{notification.Importance.ToUpperInvariant()}] {notification.Subject}*\n{notification.Content}";

        if (string.IsNullOrWhiteSpace(webhookUrl))
        {
            (logger ?? Console.WriteLine)($"[Notifier:chat] To: {recipient.Email} | {notification.Subject}: {notification.Content}");
            return;
        }

        try
        {
            var client = httpClient ?? SharedHttp;
            using var response = await client.PostAsJsonAsync(
                webhookUrl,
                new { text = formatted, content = formatted },
                cancellationToken);
            response.EnsureSuccessStatusCode();
        }
        catch (HttpRequestException ex)
        {
            throw new NotifierTransportException($"Failed to deliver chat notification to webhook: {ex.Message}", ex);
        }
    }
}