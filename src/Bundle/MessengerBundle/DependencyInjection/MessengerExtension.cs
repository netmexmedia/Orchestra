using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.Messenger;
using Orchestra.Component.Messenger.Retry;
using Orchestra.Component.Messenger.Transport;
using Orchestra.Component.Notifier;
using Orchestra.Component.Notifier.Channel;
using Orchestra.Contracts.Mailer;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Bundle.MessengerBundle.DependencyInjection;

public sealed class MessengerExtension : BundleExtension
{
    public override string Alias => MessengerParameters.Alias;

    public override void Load(ConfigurationTree config, ContainerBuilder container)
    {
        container.RegisterForAutoconfiguration<IMiddleware>().AddTag(MessengerTags.Middleware);

        var mailerDsn = ResolveParameter(
            config,
            MessengerParameters.MailerDsnConfigKey,
            MessengerParameters.MailerDsnEnvVar,
            MessengerParameters.DefaultMailerDsn)!;

        var chatDsn = ResolveParameter(
            config,
            MessengerParameters.ChatWebhookDsnConfigKey,
            MessengerParameters.ChatWebhookDsnEnvVar);

        container.SetParameter(MessengerParameters.MailerDsn, mailerDsn);
        container.SetParameter(MessengerParameters.ChatWebhookDsn, chatDsn);

        var retrySection = config.GetSection("retry");
        var maxRetries = retrySection.GetInt("max_retries", 3);
        var delayMs = retrySection.GetInt("delay_ms", 1000);
        var maxDelayMs = retrySection.GetInt("max_delay_ms", 60000);
        var multiplier = retrySection.Root.TryGetValue("multiplier", out var multRaw) && multRaw is not null
            ? Convert.ToDouble(multRaw)
            : 2.0;

        container.TryRegisterInstance<IRetryStrategy>(new MultiplierRetryStrategy(
            maxRetries: maxRetries,
            delay: TimeSpan.FromMilliseconds(delayMs),
            multiplier: multiplier,
            maxDelay: TimeSpan.FromMilliseconds(maxDelayMs)));

        container.TryRegister<IFailedMessageTransport, InMemoryFailedMessageTransport>();

        LoadEmbeddedServices(typeof(MessengerBundle).Assembly, container);
        RegisterBundleCommands(typeof(MessengerBundle).Assembly, container);

        if (container.Has(typeof(MessageBus)))
        {
            container.Definitions[typeof(MessageBus)].Factory = c => new MessageBus(
                retryStrategy: c.Get<IRetryStrategy>(),
                failedTransport: c.Get<IFailedMessageTransport>());
        }

        if (!container.Has(typeof(INotifier)))
        {
            container.Register<INotifier>(c => new ChannelNotifier([
                new EmailChannel(c.Get<IMailer>()),
                new WebhookChatChannel(chatDsn)
            ]));
        }
    }
}
