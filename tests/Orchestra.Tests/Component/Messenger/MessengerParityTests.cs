using Orchestra.Bundle.MessengerBundle.Command;
using Orchestra.Component.Messenger;
using Orchestra.Component.Messenger.Handler;
using Orchestra.Component.Messenger.Retry;
using Orchestra.Component.Messenger.Transport;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;
using Xunit;
using MiddlewareNext = Orchestra.Contracts.Messenger.MiddlewareNext;

namespace Orchestra.Tests.Component.Messenger;

public class MessengerParityTests
{
    public sealed record AuditOrderMessage(int OrderId);
    public sealed record FlakyEmailMessage(string Recipient);

    private sealed class AuditMiddleware(List<string> trace) : IMiddleware
    {
        public async Task<Envelope> HandleAsync(Envelope envelope, MiddlewareNext next, CancellationToken cancellationToken = default)
        {
            trace.Add($"before:{envelope.Message.GetType().Name}");
            var result = await next(envelope, cancellationToken);
            trace.Add($"after:{result.Stamps.Count}");
            return result;
        }
    }

    [Fact]
    public async Task Envelope_Stamps_AndMiddlewarePipeline_WorkEndToEnd()
    {
        var trace = new List<string>();
        var bus = new MessageBus([new AuditMiddleware(trace)]);

        bus.AddHandler(new RegisteredHandler(typeof(AuditOrderMessage), (msg, _) =>
        {
            trace.Add($"handled:{((AuditOrderMessage)msg).OrderId}");
            return Task.CompletedTask;
        }));

        var resultEnvelope = await bus.DispatchEnvelopeAsync(
            new AuditOrderMessage(42),
            [DelayStamp.FromMilliseconds(0), new TransportMessageIdStamp("msg-42")]);

        Assert.Equal("msg-42", resultEnvelope.Last<TransportMessageIdStamp>()?.Id);
        Assert.True(resultEnvelope.Has<HandledStamp>());
        Assert.Equal(["before:AuditOrderMessage", "handled:42", "after:3"], trace);
    }

    [Fact]
    public async Task AsyncRetries_DeadLetterTransport_AndFailedCommands_WorkEndToEnd()
    {
        var failedTransport = new InMemoryFailedMessageTransport();
        var retryStrategy = new MultiplierRetryStrategy(maxRetries: 2, delay: TimeSpan.FromMilliseconds(1), multiplier: 1.0);
        var bus = new MessageBus(retryStrategy: retryStrategy, failedTransport: failedTransport);

        var attempts = 0;
        var shouldFail = true;

        bus.AddHandler(new RegisteredHandler(
            typeof(FlakyEmailMessage),
            (msg, _) =>
            {
                attempts++;
                if (shouldFail)
                    throw new InvalidOperationException("SMTP timeout");
                return Task.CompletedTask;
            },
            IsAsync: true));

        await bus.DispatchAsync(new FlakyEmailMessage("ada@example.com"));

        // 1 initial attempt + 2 retries = 3 total attempts before landing in dead-letter transport
        var drained = await bus.DrainAsync();
        Assert.Equal(3, drained);
        Assert.Equal(3, attempts);

        var failedEntries = await failedTransport.AllAsync();
        var failed = Assert.Single(failedEntries);
        Assert.Contains("SMTP timeout", failed.FailureReason);
        Assert.True(failed.Envelope.Has<ErrorDetailsStamp>());

        var console = new Orchestra.Component.Console.ConsoleApplication();
        console.Add(new MessengerFailedShowCommand(failedTransport));
        console.Add(new MessengerFailedRetryCommand(bus, failedTransport));
        console.Add(new MessengerFailedRemoveCommand(failedTransport));

        // Inspect via messenger:failed:show
        var showExit = await console.RunAsync(["messenger:failed:show"]);
        Assert.Equal(0, showExit);

        // Retry via messenger:failed:retry after fixing downstream SMTP
        shouldFail = false;
        var retryExit = await console.RunAsync(["messenger:failed:retry", failed.Id]);
        Assert.Equal(0, retryExit);

        Assert.Empty(await failedTransport.AllAsync());
        Assert.Equal(1, await bus.DrainAsync());
        Assert.Equal(4, attempts);
    }
}
