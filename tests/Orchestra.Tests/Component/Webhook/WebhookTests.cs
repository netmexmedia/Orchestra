using System.Text.Json;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Webhook;
using Orchestra.Component.Webhook.Client;
using Orchestra.Component.Webhook.Controller;
using Orchestra.Component.Webhook.Exception;
using Orchestra.Component.Webhook.Matcher;
using Orchestra.Component.Webhook.Messenger;
using Orchestra.Component.Webhook.Parser;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Webhook;
using Orchestra.Contracts.Webhook.Attribute;
using HmacWebhookParser = Orchestra.Component.Webhook.Parser.HmacWebhookParser;

namespace Orchestra.Tests.Component.Webhook;

public sealed class WebhookTests
{
    private const string TestSecret = "super-secret-webhook-key-123";

    private sealed class RecordingMessageBus : IMessageBus
    {
        public List<object> Dispatched { get; } = [];

        Task IMessageBus.DispatchAsync<TMessage>(TMessage message, CancellationToken cancellationToken)
        {
            if (message is not null)
            {
                Dispatched.Add(message);
            }

            return Task.CompletedTask;
        }

        Task<Envelope> IMessageBus.DispatchEnvelopeAsync(
            object message,
            IEnumerable<IStamp>? stamps,
            CancellationToken cancellationToken)
        {
            Dispatched.Add(message);
            return Task.FromResult(new Envelope(message, stamps));
        }
    }

    [AsRemoteEventConsumer("github")]
    private sealed class GitHubConsumer : IRemoteEventConsumer
    {
        public List<RemoteEvent> Received { get; } = [];

        public ValueTask ConsumeAsync(RemoteEvent remoteEvent, CancellationToken cancellationToken = default)
        {
            Received.Add(remoteEvent);
            return ValueTask.CompletedTask;
        }
    }

    [AsRemoteEventConsumer("stripe")]
    private sealed class StripeConsumer : IRemoteEventConsumer
    {
        public List<RemoteEvent> Received { get; } = [];

        public ValueTask ConsumeAsync(RemoteEvent remoteEvent, CancellationToken cancellationToken = default)
        {
            Received.Add(remoteEvent);
            return ValueTask.CompletedTask;
        }
    }

    private sealed class WildcardConsumer : IRemoteEventConsumer
    {
        public List<RemoteEvent> Received { get; } = [];

        public ValueTask ConsumeAsync(RemoteEvent remoteEvent, CancellationToken cancellationToken = default)
        {
            Received.Add(remoteEvent);
            return ValueTask.CompletedTask;
        }
    }

    [Fact]
    public void HmacWebhookParser_ValidHubSignature256_ParsesRemoteEvent()
    {
        var parser = new HmacWebhookParser("github");
        var body = """{"type":"push","id":"evt_101","ref":"refs/heads/main"}""";
        var signature = WebhookSigner.ComputeHubSignature256(body, TestSecret);

        var headers = new Dictionary<string, string>
        {
            [WebhookConstants.HubSignature256Header] = signature
        };

        var remoteEvent = parser.Parse(body, headers, TestSecret);

        Assert.Equal("push", remoteEvent.Name);
        Assert.Equal("evt_101", remoteEvent.Id);
        Assert.Equal("refs/heads/main", remoteEvent.GetStringProperty("ref"));
    }

    [Fact]
    public void HmacWebhookParser_ValidRawXSignature_ParsesRemoteEvent()
    {
        var parser = new HmacWebhookParser("custom");
        var body = """{"event":"invoice.paid","id":999}""";
        var rawHex = WebhookSigner.ComputeHexDigest(body, TestSecret);

        var headers = new Dictionary<string, string>
        {
            [WebhookConstants.SignatureHeader] = rawHex
        };

        var remoteEvent = parser.Parse(body, headers, TestSecret);

        Assert.Equal("invoice.paid", remoteEvent.Name);
        Assert.Equal("999", remoteEvent.Id);
    }

    [Fact]
    public void HmacWebhookParser_PrioritizesHubSignature256OverDummyXSignature()
    {
        var parser = new HmacWebhookParser("github");
        var body = """{"type":"release","id":"rel_1"}""";
        var validHubSig = WebhookSigner.ComputeHubSignature256(body, TestSecret);

        var headers = new Dictionary<string, string>
        {
            [WebhookConstants.SignatureHeader] = "sha256=0000000000000000000000000000000000000000000000000000000000000000",
            [WebhookConstants.HubSignature256Header] = validHubSig
        };

        var remoteEvent = parser.Parse(body, headers, TestSecret);

        Assert.Equal("release", remoteEvent.Name);
        Assert.Equal("rel_1", remoteEvent.Id);
    }

    [Fact]
    public void HmacWebhookParser_InvalidOrMissingSignature_ThrowsRejectWebhookException()
    {
        var parser = new HmacWebhookParser("github");
        var body = """{"type":"push"}""";

        var missingEx = Assert.Throws<RejectWebhookException>(() =>
            parser.Parse(body, new Dictionary<string, string>(), TestSecret));
        Assert.Equal(406, missingEx.StatusCode);

        var badSigEx = Assert.Throws<RejectWebhookException>(() =>
            parser.Parse(body, new Dictionary<string, string>
            {
                [WebhookConstants.HubSignature256Header] = "sha256=deadbeef"
            }, TestSecret));
        Assert.Equal(406, badSigEx.StatusCode);
    }

    [Fact]
    public void HmacWebhookParser_EmptySecretDisallowedByDefault_ThrowsRejectWebhookException()
    {
        var parser = new HmacWebhookParser("github");
        var body = """{"type":"push"}""";

        var ex = Assert.Throws<RejectWebhookException>(() =>
            parser.Parse(body, new Dictionary<string, string>(), string.Empty));

        Assert.Equal(406, ex.StatusCode);
    }

    [Fact]
    public void HmacWebhookParser_EmptySecretExplicitlyAllowed_ParsesWithoutSignature()
    {
        var parser = new HmacWebhookParser("local-dev", allowEmptySecret: true);
        var body = """{"type":"ping"}""";

        var remoteEvent = parser.Parse(body, new Dictionary<string, string>(), string.Empty);

        Assert.Equal("ping", remoteEvent.Name);
        Assert.False(string.IsNullOrWhiteSpace(remoteEvent.Id));
    }

    [Theory]
    [InlineData("[1,2,3]")]
    [InlineData("\"just a string\"")]
    [InlineData("42")]
    [InlineData("null")]
    public void HmacWebhookParser_NonObjectJsonRoot_ThrowsInvalidWebhookPayloadException(string nonObjectJson)
    {
        var parser = new HmacWebhookParser("test", allowEmptySecret: true);

        Assert.Throws<InvalidWebhookPayloadException>(() =>
            parser.Parse(nonObjectJson, new Dictionary<string, string>(), string.Empty));
    }

    [Fact]
    public void HmacWebhookParser_NonStringTypeProperty_FallsBackToParserType()
    {
        var parser = new HmacWebhookParser("fallback-type", allowEmptySecret: true);
        var body = """{"type":12345,"event":{"nested":true}}""";

        var remoteEvent = parser.Parse(body, new Dictionary<string, string>(), string.Empty);

        Assert.Equal("fallback-type", remoteEvent.Name);
    }

    [Fact]
    public void RequestMatchers_ValidateMethodHeadersJsonAndChaining()
    {
        var matcher = new ChainRequestMatcher(
            new MethodRequestMatcher("POST"),
            new HeaderRequestMatcher("X-GitHub-Event"),
            new IsJsonRequestMatcher(requireContentTypeHeader: true));

        var validReq = new WebhookRequest(
            "POST",
            "/webhook/github",
            """{"action":"opened"}""",
            new Dictionary<string, string>
            {
                ["X-GitHub-Event"] = "pull_request",
                ["Content-Type"] = "application/json; charset=utf-8"
            });

        var wrongMethod = new WebhookRequest("GET", "/webhook/github", """{"action":"opened"}""", validReq.Headers);
        var missingHeader = new WebhookRequest("POST", "/webhook/github", """{"action":"opened"}""",
            new Dictionary<string, string> { ["Content-Type"] = "application/json" });
        var nonJsonBody = new WebhookRequest("POST", "/webhook/github", "not-json", validReq.Headers);

        Assert.True(matcher.Matches(validReq));
        Assert.False(matcher.Matches(wrongMethod));
        Assert.False(matcher.Matches(missingHeader));
        Assert.False(matcher.Matches(nonJsonBody));
    }

    [Fact]
    public void WebhookParserRegistry_NormalizesHyphensInEnvironmentLookup()
    {
        var env = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["WEBHOOK_SECRET_GITHUB_APP"] = TestSecret
        };

        var registry = new WebhookParserRegistry(
            environmentLookup: key => env.TryGetValue(key, out var v) ? v : null);

        var registration = registry.Resolve("github-app");

        Assert.Equal("github-app", registration.Parser.Type);
        Assert.Equal(TestSecret, registration.Secret);
    }

    [Fact]
    public async Task ConsumeRemoteEventHandler_RoutesOnlyToMatchingConsumers()
    {
        var githubConsumer = new GitHubConsumer();
        var stripeConsumer = new StripeConsumer();
        var wildcardConsumer = new WildcardConsumer();

        var handler = new ConsumeRemoteEventHandler([githubConsumer, stripeConsumer, wildcardConsumer]);
        using var doc = JsonDocument.Parse("""{"id":"1"}""");
        var evt = new RemoteEvent("push", "1", doc.RootElement.Clone());

        await handler.HandleAsync(new ConsumeRemoteEventMessage("github", evt));

        Assert.Single(githubConsumer.Received);
        Assert.Empty(stripeConsumer.Received);
        Assert.Single(wildcardConsumer.Received);
    }

    [Fact]
    public async Task WebhookController_FlattensMultiValueHeadersAndDispatchesToBus()
    {
        var bus = new RecordingMessageBus();
        var registry = new WebhookParserRegistry(
            parsers: [new HmacWebhookParser("github")],
            secrets: new Dictionary<string, string> { ["github"] = TestSecret });

        var controller = new WebhookController(bus, registry);
        var body = """{"type":"issues","id":"iss_42"}""";
        var signature = WebhookSigner.ComputeHubSignature256(body, TestSecret);

        var request = Request.Create(
            pathInfo: "/webhook/github",
            method: HttpMethods.Post,
            headers: new Dictionary<string, object?>
            {
                [WebhookConstants.HubSignature256Header] = signature
            },
            content: body);

        var result = await controller.Handle("github", request);

        Assert.NotNull(result);
        Assert.Equal(2, bus.Dispatched.Count);
        var envelopeMsg = Assert.IsType<ConsumeRemoteEventMessage>(bus.Dispatched[0]);
        Assert.Equal("github", envelopeMsg.Type);
        Assert.Equal("issues", envelopeMsg.Event.Name);
        Assert.Equal("iss_42", envelopeMsg.Event.Id);
        Assert.IsType<RemoteEvent>(bus.Dispatched[1]);
    }
}
