using System.Security.Cryptography;
using System.Text;
using Orchestra.Component.ExpressionLanguage;
using Orchestra.Component.Lock;
using Orchestra.Component.Webhook;
using Orchestra.Component.Workflow;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Workflow;

namespace Orchestra.Tests;

public class WorkflowAndSecurityComponentsTests
{
    private class Article { public string Status { get; set; } = "draft"; }

    [Fact]
    public async Task StateMachine_TransitionsAndBlocksInvalidStates()
    {
        var sm = new StateMachine<Article>("editorial", a => a.Status, (a, s) => a.Status = s)
            .AddTransition("submit", "draft", "review")
            .AddTransition("publish", "review", "published");

        var article = new Article();
        Assert.False(sm.Can(article, "publish"));

        await sm.ApplyAsync(article, "submit");
        Assert.Equal("review", article.Status);

        await sm.ApplyAsync(article, "publish");
        Assert.Equal("published", article.Status);

        await Assert.ThrowsAsync<TransitionNotAllowedException>(() => sm.ApplyAsync(article, "submit"));
    }

    [Fact]
    public void ExpressionEvaluator_EvaluatesOwnerAndRoleRules()
    {
        var eval = new ExpressionEvaluator();
        eval.RegisterFunction("is_granted", args => args[0]?.ToString() == "ROLE_USER");

        var vars = new Dictionary<string, object?>
        {
            ["user"] = new { Email = "author@orchestra.dev" },
            ["post"] = new { AuthorEmail = "author@orchestra.dev" }
        };

        Assert.True(eval.EvaluateBool("post.AuthorEmail == user.Email and not is_granted('ROLE_ADMIN')", vars));
    }

    [Fact]
    public void HmacWebhookParser_VerifiesValidSignatureAndRejectsTampering()
    {
        const string secret = "super-secret-key";
        const string body = """{"id":"evt_1","type":"payment.succeeded"}""";
        var sig = "sha256=" + Convert.ToHexString(
            HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body))).ToLowerInvariant();

        var parser = new HmacWebhookParser("stripe");
        var evt = parser.Parse(body, new Dictionary<string, string> { ["X-Hub-Signature-256"] = sig }, secret);
        Assert.Equal("payment.succeeded", evt.Name);

        Assert.Throws<AuthenticationException>(() =>
            parser.Parse(body, new Dictionary<string, string> { ["X-Hub-Signature-256"] = "sha256=deadbeef" }, secret));
    }

    [Fact]
    public async Task InMemoryLockFactory_PreventsConcurrentAcquisitionUntilReleased()
    {
        var factory = new InMemoryLockFactory();
        var lock1 = factory.CreateLock("job-1");
        var lock2 = factory.CreateLock("job-1");

        Assert.True(await lock1.AcquireAsync());
        Assert.False(await lock2.AcquireAsync());

        await lock1.ReleaseAsync();
        Assert.True(await lock2.AcquireAsync());
        await lock2.DisposeAsync();
    }
}
