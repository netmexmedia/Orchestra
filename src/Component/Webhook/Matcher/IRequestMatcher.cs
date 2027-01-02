namespace Orchestra.Component.Webhook.Matcher;

public interface IRequestMatcher
{
    bool Matches(WebhookRequest request);
}