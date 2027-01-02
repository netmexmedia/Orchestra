namespace Orchestra.Component.DependencyInjection.Compiler;

public static class ServiceTagNames
{
    public const string Controller = "controller.service_arguments";
    public const string EventListener = "kernel.event_listener";
    public const string EventSubscriber = "kernel.event_subscriber";
    public const string ArgumentValueResolver = "controller.argument_value_resolver";
    public const string ConsoleCommand = "console.command";
    public const string MessageHandler = "messenger.message_handler";
    public const string PeriodicTask = "scheduler.periodic_task";
    public const string Reset = "kernel.reset";
}