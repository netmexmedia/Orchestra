using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.Notifier;
using Orchestra.Component.Notifier.Channel;
using Orchestra.Contracts.Mailer;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Bundle.MessengerBundle.DependencyInjection;

public sealed class MessengerExtension : BundleExtension
{
    public override string Alias => MessengerParameters.Alias;

    public override void Load(ConfigurationTree config, ContainerBuilder container)
    {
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

        LoadEmbeddedServices(typeof(MessengerBundle).Assembly, container);
        RegisterBundleCommands(typeof(MessengerBundle).Assembly, container);

        if (!container.Has(typeof(INotifier)))
        {
            container.Register<INotifier>(c => new ChannelNotifier([
                new EmailChannel(c.Get<IMailer>()),
                new WebhookChatChannel(chatDsn)
            ]));
        }
    }
}