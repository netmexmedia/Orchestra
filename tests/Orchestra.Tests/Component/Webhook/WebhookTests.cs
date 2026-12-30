using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Messenger;
using Orchestra.Component.Messenger.Handler;
using Orchestra.Component.Webhook;
using Orchestra.Component.Webhook.Controller;
using Orchestra.Component.Webhook.Exception;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Webhook;
using Xunit;

namespace Orchestra.Tests.Component.Webhook;

public class WebhookTests
{
    private static string ComputeHmac(string body, string secret)
        => "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body)));

    [Fact]
    public void Parse_ValidatesHmacSignature_And_ExtractsEventMetadata()
    {
        var parser = new HmacWebhookParser("stripe");
        const string secret = "whsec_test_123";
        const string body = """{"id":"evt_42","type":"payment_intent.succeeded"}""";

        var headers = new Dictionary<string, string>
        {
            [WebhookConstants.HubSignature256Header] = ComputeHmac(body, secret)
        };

        var remoteEvent = parser.Parse(body, headers, secret);

        Assert.Equal("payment_intent.succeeded", remoteEvent.Name);
        Assert.Equal("evt_42", remoteEvent.Id);
    }

    [Fact]
    public void Parse_ThrowsAuthenticationException_WhenSignatureMissingOrInvalid()
    {
        var parser = new HmacWebhookParser("github");

        Assert.Throws<AuthenticationException>(() => parser.Parse("{}", new Dictionary<string, string>(), "secret"));
        Assert.Throws<AuthenticationException>(() => parser.Parse("{}", new Dictionary<string, string> { [WebhookConstants.SignatureHeader] = "sha256=deadbeef" }, "secret"));
    }

    [Fact]
    public void Parse_ThrowsInvalidWebhookPayloadException_OnMalformedJson()
    {
        var parser = new HmacWebhookParser();
        var ex = Assert.Throws<InvalidWebhookPayloadException>(() => parser.Parse("{invalid", new Dictionary<string, string>(), string.Empty));
        Assert.IsAssignableFrom<IWebhookException>(ex);
    }

    [Fact]
    public async Task WebhookController_DispatchesRemoteEventToMessageBus()
    {
        var bus = new MessageBus();
        RemoteEvent? dispatched = null;
        bus.AddHandler(new RegisteredHandler(typeof(RemoteEvent), (msg, _) =>
        {
            dispatched = (RemoteEvent)msg;
            return Task.CompletedTask;
        }));

        const string secret = "ctrl_secret";
        const string body = """{"id":"evt_99","event":"push"}""";
        Environment.SetEnvironmentVariable("WEBHOOK_SECRET_GITHUB", secret);

        try
        {
            var controller = new WebhookController(bus);
            var request = Request.Create(
                "/webhook/github",
                HttpMethods.Post,
                headers: new Dictionary<string, object?> { [WebhookConstants.HubSignature256Header] = ComputeHmac(body, secret) },
                content: body);

            await controller.Handle("github", request);

            Assert.NotNull(dispatched);
            Assert.Equal("push", dispatched!.Name);
            Assert.Equal("evt_99", dispatched.Id);
        }
        finally
        {
            Environment.SetEnvironmentVariable("WEBHOOK_SECRET_GITHUB", null);
        }
    }
}
