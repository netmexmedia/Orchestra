using Orchestra.Component.Workflow;
using Orchestra.Component.Workflow.Event;
using Orchestra.Component.Workflow.Exception;
using Orchestra.Contracts.Workflow;
using Xunit;

namespace Orchestra.Tests.Component.Workflow;

public class WorkflowTests
{
    private sealed class BlogPost
    {
        public string State { get; set; } = "draft";
        public string Title { get; set; } = string.Empty;
    }

    private static StateMachine<BlogPost> CreateWorkflow(Orchestra.Component.EventDispatcher.EventDispatcher? dispatcher = null)
        => new StateMachine<BlogPost>("blog_publishing", p => p.State, (p, s) => p.State = s, dispatcher)
            .AddTransition("submit_review", "draft", "review")
            .AddTransition("publish", "review", "published")
            .AddTransition("reject", ["review", "published"], "draft");

    [Fact]
    public async Task ApplyAsync_TransitionsState_And_DispatchesCompletedEvent()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        TransitionCompletedEvent<BlogPost>? completed = null;
        dispatcher.AddListener<TransitionCompletedEvent<BlogPost>>(e => completed = e);

        var workflow = CreateWorkflow(dispatcher);
        var post = new BlogPost { Title = "Hello Workflow" };

        Assert.Equal("draft", workflow.GetMarking(post));
        Assert.True(workflow.Can(post, "submit_review"));
        Assert.False(workflow.Can(post, "publish"));

        await workflow.ApplyAsync(post, "submit_review");

        Assert.Equal("review", post.State);
        Assert.NotNull(completed);
        Assert.Equal("draft", completed!.FromState);
        Assert.Equal("review", completed.ToState);
    }

    [Fact]
    public async Task GuardEvent_BlocksTransition_And_ThrowsTransitionNotAllowedException()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        dispatcher.AddListener<GuardEvent<BlogPost>>(e =>
        {
            if (e.Transition.Name == "publish" && string.IsNullOrWhiteSpace(e.Subject.Title))
                e.SetBlocked("Title cannot be empty before publishing.");
        });

        var workflow = CreateWorkflow(dispatcher);
        var post = new BlogPost { State = "review", Title = "" };

        Assert.False(workflow.Can(post, "publish"));
        Assert.Single(workflow.GetEnabledTransitions(post)); // Only "reject"

        var ex = await Assert.ThrowsAsync<TransitionNotAllowedException>(() => workflow.ApplyAsync(post, "publish"));
        Assert.Contains("Title cannot be empty", ex.Message);

        var defEx = new WorkflowDefinitionException("Invalid state");
        Assert.IsAssignableFrom<IWorkflowException>(defEx);
    }
}
