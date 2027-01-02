using System.Net;
using System.Text;
using Orchestra.Component.Cache.Adapter;
using Orchestra.Component.HttpClient;
using Orchestra.Component.HttpClient.Exception;
using Orchestra.Component.HttpClient.Retry;
using Orchestra.Contracts.HttpClient;
using Xunit;

namespace Orchestra.Tests.Component.HttpClient;

public sealed class HttpClientTests
{
    private sealed record UserDto(int Id, string Name);

    private sealed class DelegatingTestHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;

        public DelegatingTestHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
            => _handler = handler;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => _handler(request, cancellationToken);
    }

    [Fact]
    public async Task MockHttpClient_ResolvesUriTemplates_QueryAndJsonSerialization()
    {
        var client = new MockHttpClient(
            (_, _, _) => MockResponse.FromJson(new UserDto(42, "Ada"), 200),
            baseUri: "https://example.test");

        var response = await client.GetAsync("/users/{id}", new HttpClientOptions
        {
            Vars = new Dictionary<string, object?> { ["id"] = 42 },
            Query = new Dictionary<string, object?> { ["include"] = "roles" }
        });

        Assert.Equal(200, await response.GetStatusCodeAsync());
        Assert.Equal("https://example.test" + "/users/42?include=roles", client.Requests[0].Url);
        var user = await response.ToObjectAsync<UserDto>();
        Assert.Equal(42, user.Id);
        Assert.Equal("Ada", user.Name);
    }

    [Fact]
    public async Task MockResponse_ThrowsClientAndServerExceptions_WhenThrowOnErrorTrue()
    {
        var client = new MockHttpClient(new[]
        {
            new MockResponse("missing", 404),
            new MockResponse("boom", 503)
        });

        var r1 = await client.GetAsync("https://example.test");
        await Assert.ThrowsAsync<ClientException>(() => r1.GetContentAsync().AsTask());

        var r2 = await client.GetAsync("https://example.test");
        await Assert.ThrowsAsync<ServerException>(() => r2.GetContentAsync().AsTask());
    }

    [Fact]
    public async Task ScopingHttpClient_AppliesMatchingScopeOptions()
    {
        var inner = new MockHttpClient((_, _, _) => new MockResponse("ok", 200));
        var scoped = new ScopingHttpClient(
            inner,
            new[]
            {
                KeyValuePair.Create(
                    @"^https://payments-example\.test",
                    new HttpClientOptions { AuthBearer = "secret-pay-token" })
            });

        await scoped.GetAsync("https://payments-example.test");
        await scoped.GetAsync("https://example.test");

        Assert.Equal("secret-pay-token", inner.Requests[0].Options.AuthBearer);
        Assert.Null(inner.Requests[1].Options.AuthBearer);
    }

    [Fact]
    public async Task RetryableHttpClient_RetriesTransientStatusCodesAndHonorsRetryAfter()
    {
        var delays = new List<TimeSpan>();
        var mock = new MockHttpClient(new[]
        {
            new MockResponse("rate limited", 429, new Dictionary<string, IEnumerable<string>>
            {
                ["retry-after"] = new[] { "2" }
            }),
            new MockResponse("recovered", 200)
        });

        var retryable = new RetryableHttpClient(
            mock,
            new GenericRetryStrategy(jitter: 0),
            maxRetries: 2,
            delayFunc: (delay, _) =>
            {
                delays.Add(delay);
                return Task.CompletedTask;
            });

        var response = await retryable.GetAsync("https://example.test");

        Assert.Equal(200, await response.GetStatusCodeAsync());
        Assert.Equal("recovered", await response.GetContentAsync());
        Assert.Equal(2, mock.RequestsCount);
        Assert.Single(delays);
        Assert.Equal(TimeSpan.FromSeconds(2), delays[0]);
    }

    [Fact]
    public async Task CachingHttpClient_CachesMaxAgeResponsesAndRevalidates304()
    {
        var calls = 0;
        using var cache = new ArrayAdapter();
        var inner = new MockHttpClient((_, _, opts) =>
        {
            calls++;
            if (calls == 1)
            {
                return new MockResponse(
                    """{"id":1,"name":"Cached"}""",
                    200,
                    new Dictionary<string, IEnumerable<string>>
                    {
                        ["cache-control"] = new[] { "max-age=60" },
                        ["etag"] = new[] { "\"v1\"" }
                    });
            }

            Assert.True(opts.Headers?.ContainsKey("If-None-Match") == true);
            return new MockResponse("", 304, new Dictionary<string, IEnumerable<string>>
            {
                ["cache-control"] = new[] { "max-age=60" }
            });
        });

        var caching = new CachingHttpClient(inner, cache);

        var first = await caching.GetAsync("https://example.test");
        Assert.Equal("Cached", (await first.ToObjectAsync<UserDto>()).Name);
        Assert.Equal(1, calls);

        var second = await caching.GetAsync("https://example.test");
        Assert.Equal("Cached", (await second.ToObjectAsync<UserDto>()).Name);
        Assert.Equal(1, calls);

        var revalidated = await caching.GetAsync(
            "https://example.test",
            new HttpClientOptions { Headers = new Dictionary<string, IEnumerable<string>> { ["Cache-Control"] = new[] { "no-cache" } } });
        Assert.Equal(200, await revalidated.GetStatusCodeAsync());
        Assert.Equal("Cached", (await revalidated.ToObjectAsync<UserDto>()).Name);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task TraceableHttpClient_RecordsRequestsAndResets()
    {
        var inner = new MockHttpClient(new MockResponse("pong", 200));
        var traceable = new TraceableHttpClient(inner);

        await traceable.GetAsync("https://example.test");
        Assert.Single(traceable.TracedRequests);
        Assert.Equal("GET", traceable.TracedRequests[0].Method);

        traceable.Reset();
        Assert.Empty(traceable.TracedRequests);
    }

    [Fact]
    public async Task ResponseStream_MultiplexesChunksAcrossConcurrentResponses()
    {
        var r1 = new MockResponse(new[] { "a1", "a2" }, 200, chunkDelay: TimeSpan.FromMilliseconds(10));
        var r2 = new MockResponse(new[] { "b1" }, 200, chunkDelay: TimeSpan.FromMilliseconds(5));

        var client = new MockHttpClient(new IResponse[] { r1, r2 });
        var resp1 = await client.GetAsync("https://example.test");
        var resp2 = await client.GetAsync("https://example.test");
        var collected = new List<string>();

        await foreach (var (_, chunk) in client.Stream(new[] { resp1, resp2 }))
        {
            if (!chunk.Content.IsEmpty)
            {
                collected.Add(Encoding.UTF8.GetString(chunk.Content.Span));
            }
        }

        Assert.Equal(3, collected.Count);
        Assert.Contains("a1", collected);
        Assert.Contains("a2", collected);
        Assert.Contains("b1", collected);
    }

    [Fact]
    public async Task NativeHttpClient_FollowsRedirectsAndStripsAuthOnCrossOrigin()
    {
        var seen = new List<(Uri Uri, string Method, string? Auth)>();
        var handler = new DelegatingTestHandler((req, _) =>
        {
            seen.Add((req.RequestUri!, req.Method.Method, req.Headers.Authorization?.Parameter));
            if (seen.Count == 1)
            {
                var redirect = new HttpResponseMessage(HttpStatusCode.Found);
                redirect.Headers.Location = new Uri("https://other-example.test");
                return Task.FromResult(redirect);
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("done", Encoding.UTF8, "text/plain")
            });
        });

        using var client = new NativeHttpClient(handler: handler);
        var response = await client.PostAsync("https://origin-example.test", new HttpClientOptions
        {
            AuthBearer = "top-secret",
            Json = new { hello = "world" }
        });

        Assert.Equal(200, await response.GetStatusCodeAsync());
        Assert.Equal("done", await response.GetContentAsync());
        Assert.Equal(2, seen.Count);
        Assert.Equal("GET", seen[1].Method);
        Assert.Null(seen[1].Auth);
        Assert.Equal(1, response.GetInfo("redirect_count"));
    }

    [Fact]
    public async Task NativeHttpClient_ThrowsDecodingExceptionOnInvalidJson()
    {
        var handler = new DelegatingTestHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("not-json", Encoding.UTF8, "application/json")
        }));

        using var client = new NativeHttpClient(handler: handler);
        var response = await client.GetAsync("https://example.test");

        await Assert.ThrowsAsync<DecodingException>(() => response.ToObjectAsync<UserDto>().AsTask());
    }
}
