using System.Net;
using System.Text;
using Orchestra.Component.Broadcast;
using Orchestra.Component.Broadcast.Authorization;
using Orchestra.Component.Broadcast.Controller;
using Orchestra.Component.Broadcast.Exception;
using Orchestra.Component.Broadcast.Hub;
using Orchestra.Component.Broadcast.Jwt;
using Orchestra.Component.Broadcast.Sse;
using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Broadcast;
using ComponentInvalidArgException = Orchestra.Component.Broadcast.Exception.InvalidArgumentException;
using ComponentRuntimeException = Orchestra.Component.Broadcast.Exception.RuntimeException;
using ContractInvalidArgException = Orchestra.Contracts.Broadcast.Exception.InvalidArgumentException;
using ContractRuntimeException = Orchestra.Contracts.Broadcast.Exception.RuntimeException;

namespace Orchestra.Tests.Component.Broadcast;

public sealed class BroadcastTests
{
    private const string TestSecret = "super-secret-broadcast-jwt-signing-key-2026!";

    [Fact]
    public void Update_ValidatesTopicsDataAndRetry()
    {
        Assert.Throws<ContractInvalidArgException>(() => new Update(Array.Empty<string>(), "data"));
        Assert.Throws<ContractInvalidArgException>(() => new Update([""], "data"));
        Assert.Throws<ContractInvalidArgException>(() => new Update(["   "], "data"));
        Assert.Throws<ContractInvalidArgException>(() => new Update("books/1", null!));
        Assert.Throws<ContractInvalidArgException>(() => new Update("books/1", "data", retry: -1));

        var single = new Update("books/1", "{\"title\":\"Dune\"}", @private: true, id: "evt-1", type: "book.updated", retry: 3000);
        Assert.Single(single.Topics);
        Assert.Equal("books/1", single.Topics[0]);
        Assert.Equal("{\"title\":\"Dune\"}", single.Data);
        Assert.True(single.Private);
        Assert.Equal("evt-1", single.Id);
        Assert.Equal("book.updated", single.Type);
        Assert.Equal(3000, single.Retry);
    }

    [Fact]
    public void SseEventFormatter_FormatsFieldsAndSanitizesHeaderInjection()
    {
        var maliciousUpdate = new Update(
            "books/1",
            "line1\r\nline2\nline3\0",
            id: "123\r\ndata: injected",
            type: "update\nevent: fake",
            retry: 2500);

        var formatted = SseEventFormatter.FormatUpdate(maliciousUpdate);

        Assert.Equal(
            "id: 123data: injected\n" +
            "event: updateevent: fake\n" +
            "retry: 2500\n" +
            "data: line1\n" +
            "data: line2\n" +
            "data: line3\n\n",
            formatted);
    }

    [Fact]
    public async Task InMemoryHub_PublishesToMatchingAndWildcardSubscribers()
    {
        var hub = new InMemoryHub();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var matchingEvents = new List<Update>();
        var wildcardEvents = new List<Update>();

        var sub1Ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sub2Ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var sub1Task = Task.Run(async () =>
        {
            var enumerator = hub.SubscribeAsync(["books/42"], cts.Token).GetAsyncEnumerator(cts.Token);
            sub1Ready.SetResult();
            if (await enumerator.MoveNextAsync())
                matchingEvents.Add(enumerator.Current);
            await enumerator.DisposeAsync();
        }, cts.Token);

        var sub2Task = Task.Run(async () =>
        {
            var enumerator = hub.SubscribeAsync(["*"], cts.Token).GetAsyncEnumerator(cts.Token);
            sub2Ready.SetResult();
            if (await enumerator.MoveNextAsync())
                wildcardEvents.Add(enumerator.Current);
            await enumerator.DisposeAsync();
        }, cts.Token);

        await Task.WhenAll(sub1Ready.Task, sub2Ready.Task);
        while (hub.SubscriberCount < 2)
            await Task.Delay(5, cts.Token);

        await hub.PublishAsync(new Update("books/99", "ignored"), cts.Token);
        var publishedId = await hub.PublishAsync(new Update("books/42", "matched"), cts.Token);

        await Task.WhenAll(sub1Task, sub2Task);

        Assert.Single(matchingEvents);
        Assert.Equal(publishedId, matchingEvents[0].Id);
        Assert.Equal("matched", matchingEvents[0].Data);

        Assert.Single(wildcardEvents);
        Assert.Equal("ignored", wildcardEvents[0].Data);
        Assert.Equal(0, hub.SubscriberCount);
    }

    [Fact]
    public async Task InMemoryHub_ReplaysMissedEventsViaLastEventId()
    {
        var hub = new InMemoryHub(historyCapacity: 10);

        var id1 = await hub.PublishAsync(new Update("chat/general", "msg-1"));
        var id2 = await hub.PublishAsync(new Update("chat/general", "msg-2"));
        var id3 = await hub.PublishAsync(new Update("chat/general", "msg-3"));

        Assert.Equal(3, hub.HistoryCount);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var replayed = new List<Update>();

        await foreach (var update in hub.SubscribeAsync(["chat/general"], lastEventId: id1, cancellationToken: cts.Token))
        {
            replayed.Add(update);
            if (replayed.Count == 2)
                break;
        }

        Assert.Equal(2, replayed.Count);
        Assert.Equal(id2, replayed[0].Id);
        Assert.Equal("msg-2", replayed[0].Data);
        Assert.Equal(id3, replayed[1].Id);
        Assert.Equal("msg-3", replayed[1].Data);

        hub.Reset();
        Assert.Equal(0, hub.HistoryCount);
    }

    [Fact]
    public async Task InMemoryHub_FiltersPrivateUpdatesByAuthorizedTopics()
    {
        var hub = new InMemoryHub();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var unauthReceived = new List<Update>();
        var authReceived = new List<Update>();

        var unauthTask = Task.Run(async () =>
        {
            await foreach (var u in hub.SubscribeAsync(["*"], authorizedTopics: null, cancellationToken: cts.Token))
            {
                unauthReceived.Add(u);
                break;
            }
        }, cts.Token);

        var authTask = Task.Run(async () =>
        {
            await foreach (var u in hub.SubscribeAsync(["*"], authorizedTopics: ["books/{id}"], cancellationToken: cts.Token))
            {
                authReceived.Add(u);
                if (authReceived.Count == 2)
                    break;
            }
        }, cts.Token);

        while (hub.SubscriberCount < 2)
            await Task.Delay(5, cts.Token);

        await hub.PublishAsync(new Update("books/42", "secret-42", @private: true), cts.Token);
        await hub.PublishAsync(new Update("books/42", "public-msg", @private: false), cts.Token);

        await Task.WhenAll(unauthTask, authTask);

        Assert.Single(unauthReceived);
        Assert.Equal("public-msg", unauthReceived[0].Data);

        Assert.Equal(2, authReceived.Count);
        Assert.Equal("secret-42", authReceived[0].Data);
        Assert.Equal("public-msg", authReceived[1].Data);
    }

    [Fact]
    public void JwtTokenFactory_CreatesAndValidatesTokensWithExpiryAndMultiSegmentUriTemplates()
    {
        var now = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
        var timeProvider = new FixedTimeProvider(now);
        var factory = new JwtTokenFactory(TestSecret, TimeSpan.FromMinutes(10), timeProvider);

        var token = factory.Create(
            subscribe: ["users/{userId}/books/{bookId}"],
            publish: ["*"]);

        Assert.True(factory.TryValidate(token, out var claims));
        Assert.NotNull(claims);
        Assert.Equal(["users/{userId}/books/{bookId}"], claims.Subscribe);
        Assert.Equal(["*"], claims.Publish);

        Assert.True(BroadcastTokenValidator.IsTopicAuthorized(claims.Subscribe, "users/7/books/42"));
        Assert.False(BroadcastTokenValidator.IsTopicAuthorized(claims.Subscribe, "users/7/books/42/reviews"));
        Assert.False(BroadcastTokenValidator.IsTopicAuthorized(claims.Subscribe, "users//books/42"));
        Assert.False(BroadcastTokenValidator.IsTopicAuthorized(claims.Subscribe, "users/7/orders/42"));

        // Tampered token fails validation
        Assert.False(factory.TryValidate(token + "x", out _));

        // Expired token fails validation
        timeProvider.Advance(TimeSpan.FromMinutes(11));
        Assert.False(factory.TryValidate(token, out _));
    }

    [Fact]
    public void BroadcastAuthorization_SetsCookiesAndDiscoveryHeaders()
    {
        var hub = new InMemoryHub(url: "http://internal-hub/broadcast", publicUrl: "https://example.test");
        var factory = new JwtTokenFactory(TestSecret, TimeSpan.FromHours(1));
        var auth = new BroadcastAuthorization(hub, factory, cookieLifetime: TimeSpan.FromHours(1));

        var response = new Response();
        auth.SetCookie(response, subscribe: ["books/42"]);
        auth.AddDiscoveryHeader(response);

        var setCookie = response.Headers.Get<string>(HttpHeaders.SetCookie);
        Assert.NotNull(setCookie);
        Assert.Contains("broadcastAuthorization=", setCookie, StringComparison.Ordinal);
        Assert.Contains("Path=/;", setCookie, StringComparison.Ordinal);
        Assert.Contains("HttpOnly", setCookie, StringComparison.Ordinal);
        Assert.Contains("SameSite=Strict", setCookie, StringComparison.Ordinal);
        Assert.Contains("Secure", setCookie, StringComparison.Ordinal);
        Assert.Contains("Max-Age=3600", setCookie, StringComparison.Ordinal);

        var link = response.Headers.Get<string>(BroadcastConstants.LinkHeader);
        Assert.Equal("<https://example.test>; rel=\"broadcast\"", link);

        var clearResponse = new Response();
        auth.ClearCookie(clearResponse);
        var clearCookie = clearResponse.Headers.Get<string>(HttpHeaders.SetCookie);
        Assert.NotNull(clearCookie);
        Assert.Contains("Max-Age=0", clearCookie, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HttpHub_PostsFormUrlEncodedUpdateWithBearerJwt()
    {
        HttpRequestMessage? capturedRequest = null;
        string? capturedFormBody = null;

        var handler = new StubHttpMessageHandler(async (req, ct) =>
        {
            capturedRequest = req;
            capturedFormBody = await req.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("urn:orchestra:broadcast:999")
            };
        });

        using var invoker = new HttpMessageInvoker(handler);
        var provider = new StaticTokenProvider("jwt-publisher-token");
        using var hub = new HttpHub("https://example.test", provider, httpClient: invoker);

        var returnedId = await hub.PublishAsync(
            new Update(["topic/a", "topic/b"], "{\"ok\":true}", @private: true, id: "custom-id", type: "demo", retry: 1500));

        Assert.Equal("urn:orchestra:broadcast:999", returnedId);
        Assert.NotNull(capturedRequest);
        Assert.Equal(HttpMethod.Post, capturedRequest.Method);
        Assert.Equal("Bearer", capturedRequest.Headers.Authorization?.Scheme);
        Assert.Equal("jwt-publisher-token", capturedRequest.Headers.Authorization?.Parameter);
        Assert.NotNull(capturedFormBody);
        Assert.Contains("topic=topic%2Fa", capturedFormBody, StringComparison.Ordinal);
        Assert.Contains("topic=topic%2Fb", capturedFormBody, StringComparison.Ordinal);
        Assert.Contains("private=on", capturedFormBody, StringComparison.Ordinal);
        Assert.Contains("id=custom-id", capturedFormBody, StringComparison.Ordinal);
        Assert.Contains("type=demo", capturedFormBody, StringComparison.Ordinal);
        Assert.Contains("retry=1500", capturedFormBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HttpHub_ThrowsRuntimeExceptionOnNonSuccessStatus()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden)
            {
                Content = new StringContent("Unauthorized publisher")
            }));

        using var invoker = new HttpMessageInvoker(handler);
        using var hub = new HttpHub("https://example.test", new StaticTokenProvider("bad-jwt"), httpClient: invoker);

        var ex = await Assert.ThrowsAsync<ComponentRuntimeException>(() =>
            hub.PublishAsync(new Update("topic/a", "hello")));
        Assert.IsAssignableFrom<IBroadcastException>(ex);
    }

    [Fact]
    public async Task TraceableHubAndHubRegistry_TrackPublicationsAndResolveNamedHubs()
    {
        var defaultInner = new InMemoryHub("http://default/broadcast");
        var secondaryInner = new InMemoryHub("http://secondary/broadcast");
        var traceable = new TraceableHub(defaultInner);

        var registry = new HubRegistry(new Dictionary<string, IHub>
        {
            [BroadcastConstants.DefaultHubName] = traceable,
            ["secondary"] = secondaryInner
        });

        Assert.Same(traceable, registry.GetHub());
        Assert.Same(secondaryInner, registry.GetHub("secondary"));

        var ex = Assert.Throws<ComponentInvalidArgException>(() => registry.GetHub("missing"));
        Assert.IsAssignableFrom<IBroadcastException>(ex);

        await traceable.PublishAsync(new Update("orders/1", "{\"status\":\"paid\"}"));
        Assert.Equal(1, traceable.Count);
        Assert.Equal("orders/1", traceable.GetMessages()[0].Update.Topics[0]);

        traceable.Reset();
        Assert.Equal(0, traceable.Count);
    }

    [Fact]
    public async Task BroadcastController_SupportsLastEventIdReplayAndPrivateTopicAuthorization()
    {
        var hub = new InMemoryHub();
        var factory = new JwtTokenFactory(TestSecret, TimeSpan.FromMinutes(10));
        var validator = new BroadcastTokenValidator(factory);
        var controller = new BroadcastController(hub, pollTimeout: TimeSpan.FromMilliseconds(150), tokenValidator: validator);

        var firstId = await hub.PublishAsync(new Update("orders/42", "first", id: "evt-1"));
        await hub.PublishAsync(new Update("orders/42", "secret-update", @private: true, id: "evt-2"));

        // Invalid JWT returns 401
        var badRequest = new Request();
        badRequest.Query.Set("topic", "orders/42");
        badRequest.Headers.Set("Authorization", "Bearer invalid.jwt.token");

        var badResponse = await controller.Subscribe(badRequest);
        Assert.Equal(HttpStatusCodes.Unauthorized, badResponse.StatusCode);

        // Valid JWT with Last-Event-ID replays evt-2
        var subscriberJwt = factory.Create(subscribe: ["orders/42"]);
        var validRequest = new Request();
        validRequest.Query.Set("topic", "orders/42");
        validRequest.Headers.Set("Authorization", $"Bearer {subscriberJwt}");
        validRequest.Headers.Set("Last-Event-ID", firstId);

        var okResponse = await controller.Subscribe(validRequest);
        Assert.Equal(HttpStatusCodes.Ok, okResponse.StatusCode);
        Assert.Equal(BroadcastConstants.EventStreamMimeType, okResponse.Headers.Get<string>(HttpHeaders.ContentType));
        Assert.Contains("id: evt-2\n", okResponse.Content, StringComparison.Ordinal);
        Assert.Contains("data: secret-update\n\n", okResponse.Content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BroadcastController_SupportsContinuousStreamingResponse()
    {
        var hub = new InMemoryHub();
        var controller = new BroadcastController(
            hub,
            pollTimeout: TimeSpan.FromSeconds(2),
            heartbeatInterval: TimeSpan.FromMilliseconds(50));

        await hub.PublishAsync(new Update("news", "breaking", id: "n-1"));
        await hub.PublishAsync(new Update("news", "follow-up", id: "n-2"));

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));
        var request = new Request();
        request.Query.Set("topic", "news");
        request.Query.Set("stream", "1");
        request.Query.Set("lastEventId", "n-1");

        var response = await controller.Subscribe(request, cts.Token);
        var streamed = Assert.IsType<StreamedResponse>(response);

        using var output = new MemoryStream();
        try
        {
            await streamed.SendContentAsync(output, cts.Token);
        }
        catch (OperationCanceledException)
        {
            // StreamedResponse.SendContentAsync flushes with cts.Token after cancellation
        }

        var text = Encoding.UTF8.GetString(output.ToArray());
        Assert.Contains("id: n-2\ndata: follow-up\n\n", text, StringComparison.Ordinal);
        Assert.Contains(": keepalive\n\n", text, StringComparison.Ordinal);
    }

    private sealed class FixedTimeProvider(DateTimeOffset initialTime) : TimeProvider
    {
        private DateTimeOffset _now = initialTime;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan delta) => _now = _now.Add(delta);
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => handler(request, cancellationToken);
    }
}
