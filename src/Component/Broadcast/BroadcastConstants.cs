namespace Orchestra.Component.Broadcast;

public static class BroadcastConstants
{
    public const string WildcardTopic = "*";
    public const string EndpointPath = "/broadcast";
    public const string TopicQueryParam = "topic";

    public const string EventStreamMimeType = "text/event-stream; charset=utf-8";
    public const string NoCacheControl = "no-cache";
    public const string AccelBufferingHeader = "X-Accel-Buffering";
    public const string AccelBufferingDisabled = "no";
    public const string KeepAliveFrame = ": keepalive\n";

    public const int DefaultPollTimeoutSeconds = 15;
}