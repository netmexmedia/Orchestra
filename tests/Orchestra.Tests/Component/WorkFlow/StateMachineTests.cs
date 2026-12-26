using Orchestra.Component.Workflow;
using Orchestra.Contracts.Workflow;

namespace Orchestra.Tests.Component.Workflow;

public sealed class StateMachineTests
{
    private sealed class Article { public string Status { get; set; } = "draft"; }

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
}