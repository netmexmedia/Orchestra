using System.Reflection;
using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.Console;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.Mailer;
using Orchestra.Component.Messenger;
using Orchestra.Component.Notifier;
using Orchestra.Component.Notifier.Channel;
using Orchestra.Contracts.Mailer;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Notifier;
using TaskScheduler = Orchestra.Component.Scheduler.TaskScheduler;

namespace Orchestra.Bundle.MessengerBundle;

public sealed class MessengerBundle : IOrchestraBundle
{
    public string Alias => "messenger";

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        var messageBus = new MessageBus();
        container.TryRegisterInstance(messageBus);
        container.TryRegisterInstance<IMessageBus>(messageBus);

        var scheduler = new TaskScheduler(messageBus);
        container.TryRegisterInstance(scheduler);

        var mailerDsn = config.GetString("mailer_dsn")
                        ?? Environment.GetEnvironmentVariable("MAILER_DSN")
                        ?? "log://default";
        var mailer = new DsnMailer(mailerDsn);
        container.TryRegisterInstance<IMailer>(mailer);

        var chatWebhook = config.GetString("chat_webhook_dsn")
                          ?? Environment.GetEnvironmentVariable("CHAT_WEBHOOK_DSN");
        var notifier = new ChannelNotifier([
            new EmailChannel(container.Get<IMailer>()),
            new WebhookChatChannel(chatWebhook)
        ]);
        container.TryRegisterInstance(notifier);
        container.TryRegisterInstance<INotifier>(notifier);

        container.ScanAssembly(typeof(MessageBus).Assembly, t => t.GetCustomAttribute<AsCommandAttribute>() is not null);
        container.ScanAssembly(typeof(TaskScheduler).Assembly, t => t.GetCustomAttribute<AsCommandAttribute>() is not null);

        container.AddCompilerPass(new RegisterMessageHandlersPass());
        container.AddCompilerPass(new RegisterScheduledTasksPass());
    }
}