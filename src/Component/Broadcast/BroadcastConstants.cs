namespace Orchestra.Component.Broadcast;

public static class BroadcastConstants
{
    public const string WildcardTopic = "*";
    public const string DefaultHubName = "default";
    public const string EndpointPath = "/broadcast";
    public const string TopicQueryParam = "topic";
    public const string LastEventIdQueryParam = "lastEventId";
    public const string StreamQueryParam = "stream";

    public const string LastEventIdHeader = "Last-Event-ID";
    public const string LinkHeader = "Link";
    public const string AuthorizationCookieName = "broadcastAuthorization";
    public const string BroadcastLinkRel = "broadcast";
    public const string JwtClaimNamespace = "broadcast";

    public const string EventStreamMimeType = "text/event-stream; charset=utf-8";
    public const string NoCacheControl = "no-cache";
    public const string AccelBufferingHeader = "X-Accel-Buffering";
    public const string AccelBufferingDisabled = "no";
    public const string KeepAliveFrame = ": keepalive";

    public const int DefaultPollTimeoutSeconds = 15;
    public const int DefaultHeartbeatIntervalSeconds = 15;
    public const int DefaultHistoryCapacity = 1024;
    public const int DefaultSubscriberChannelCapacity = 256;
}