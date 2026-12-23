using System.Net.Http.Json;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Channel;

public class WebhookChatChannel(string? webhookUrl = null) : INotificationChannel
{
    private static readonly HttpClient Http = new();

    public string Name => "chat";

    public async Task SendAsync(Notification notification, Recipient recipient, CancellationToken cancellationToken = default)
    {
        var formatted = $"*[{notification.Importance.ToUpperInvariant()}] {notification.Subject}*\n{notification.Content}";

        if (string.IsNullOrWhiteSpace(webhookUrl))
        {
            Console.WriteLine($"[Notifier:chat] To: {recipient.Email} | {notification.Subject}: {notification.Content}");
            return;
        }

        // Compatible with both Slack ("text") and Discord ("content") incoming webhooks
        await Http.PostAsJsonAsync(webhookUrl, new { text = formatted, content = formatted }, cancellationToken);
    }
}