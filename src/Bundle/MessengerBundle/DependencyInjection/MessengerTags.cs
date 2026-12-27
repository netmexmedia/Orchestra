namespace Orchestra.Bundle.MessengerBundle.DependencyInjection;

public static class MessengerTags
{
    public const string MessageHandler = "messenger.message_handler";
    public const string Middleware = "messenger.middleware";
    public const string PeriodicTask = "scheduler.periodic_task";

    public static class HandlerAttributes
    {
        public const string Priority = "priority";
        public const string Async = "async";
        public const string Method = "method";
        public const string Message = "message";
        public const string DefaultMethod = "InvokeAsync";
    }

    public static class TaskAttributes
    {
        public const string Interval = "interval";
        public const string Description = "description";
        public const int DefaultIntervalSeconds = 60;
    }
}