using Orchestra.Component.EventDispatcher;
using Orchestra.Component.Workflow;
using Orchestra.Component.Workflow.Dumper;
using Orchestra.Component.Workflow.Event;
using Orchestra.Component.Workflow.Exception;
using Orchestra.Component.Workflow.MarkingStore;
using Orchestra.Component.Workflow.Metadata;
using Orchestra.Component.Workflow.Registry;
using Orchestra.Component.Workflow.Validator;
using Orchestra.Contracts.Workflow;
using Orchestra.Contracts.Workflow.Exception;
using Xunit;

namespace Orchestra.Tests.Component.Workflow;

public sealed class WorkflowTests
{
    private sealed class Order
    {
        public string State { get; set; } = "draft";
        public bool IsPaid { get; set; }
        public bool HasManagerApproval { get; set; }
    }

    private sealed class Article
    {
        public Dictionary<string, int> Places { get; set; } = new(StringComparer.Ordinal);
        public List<string> PlaceList { get; set; } = [];
        public string Marking { get; set; } = string.Empty;
    }

    private sealed class UnrelatedSubject;

    [Fact]
    public async Task StateMachine_DelegateConstructor_BackwardCompatibleLifecycleWorks()
    {
        var sm = new StateMachine<Order>("order", o => o.State, (o, s) => o.State = s)
            .AddTransition("submit", "draft", "submitted")
            .AddTransition("approve", "submitted", "approved")
            .AddTransition("cancel", ["draft", "submitted"], "cancelled");

        var order = new Order();

        Assert.Equal("draft", sm.GetMarking(order));
        Assert.True(sm.Can(order, "submit"));
        Assert.True(sm.Can(order, "cancel"));
        Assert.False(sm.Can(order, "approve"));

        var enabled = sm.GetEnabledTransitions(order);
        Assert.Equal(["submit", "cancel"], enabled.Select(t => t.Name));

        await sm.ApplyAsync(order, "submit");
        Assert.Equal("submitted", order.State);

        await sm.ApplyAsync(order, "approve");
        Assert.Equal("approved", order.State);
        Assert.Empty(sm.GetEnabledTransitions(order));
    }

    [Fact]
    public async Task StateMachine_SameNamedTransitionsAcrossBranches_EvaluatesAllCandidates()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        dispatcher.AddListener<GuardEvent<Order>>(e =>
        {
            if (e.Transition.ToState == "rejected" && !e.Subject.HasManagerApproval)
                e.SetBlocked("Manager approval required for direct rejection.");
        });

        var definition = new DefinitionBuilder()
            .SetInitialPlaces("review")
            .AddTransition("reject", "review", "rejected")
            .AddTransition("reject", "review", "needs_revision")
            .Build();

        var sm = new StateMachine<Order>(
            "review_flow",
            definition,
            new DelegateMarkingStore<Order>(o => o.State, (o, s) => o.State = s),
            dispatcher);

        var order = new Order { State = "review", HasManagerApproval = false };

        Assert.True(await sm.CanAsync(order, "reject"));
        var enabled = await sm.GetEnabledTransitionsAsync(order);
        var selected = Assert.Single(enabled);
        Assert.Equal("needs_revision", selected.ToState);

        await sm.ApplyAsync(order, "reject");
        Assert.Equal("needs_revision", order.State);
    }

    [Fact]
    public async Task StateMachine_DefensiveCopy_MutatingPassedFromListDoesNotCorruptTransition()
    {
        var sources = new List<string> { "draft" };
        var sm = new StateMachine<Order>("order", o => o.State, (o, s) => o.State = s)
            .AddTransition("publish", sources, "published");

        sources.Add("hacked_state");

        Assert.Single(sm.Transitions[0].Froms);
        Assert.Equal("draft", sm.Transitions[0].Froms[0]);
    }

    [Fact]
    public async Task Workflow_PetriNetForkAndJoin_HandlesMultipleConcurrentPlaces()
    {
        var definition = new DefinitionBuilder()
            .SetInitialPlaces("created")
            .AddTransition("start_fulfillment", ["created"], ["awaiting_payment", "awaiting_stock"])
            .AddTransition("receive_payment", ["awaiting_payment"], ["paid"])
            .AddTransition("reserve_stock", ["awaiting_stock"], ["stock_reserved"])
            .AddTransition("prepare_shipment", ["paid", "stock_reserved"], ["ready_to_ship"])
            .Build();

        var workflow = new Workflow<Article>(
            "fulfillment",
            definition,
            new MethodMarkingStore<Article>(singleState: false, propertyName: nameof(Article.Places)));

        var article = new Article();
        Assert.Equal("created", workflow.GetMarking(article));

        await workflow.ApplyAsync(article, "start_fulfillment");
        var marking = workflow.GetPetriMarking(article);
        Assert.True(marking.Has("awaiting_payment"));
        Assert.True(marking.Has("awaiting_stock"));
        Assert.False(workflow.Can(article, "prepare_shipment"));

        await workflow.ApplyAsync(article, "receive_payment");
        Assert.True(article.Places.ContainsKey("paid"));
        Assert.True(article.Places.ContainsKey("awaiting_stock"));
        Assert.False(workflow.Can(article, "prepare_shipment"));

        await workflow.ApplyAsync(article, "reserve_stock");
        Assert.True(workflow.Can(article, "prepare_shipment"));

        await workflow.ApplyAsync(article, "prepare_shipment");
        Assert.Equal("ready_to_ship", workflow.GetMarking(article));
        Assert.Single(article.Places);
    }

    [Fact]
    public async Task Workflow_DispatchesFullSymfonyLifecycleEventsInOrder()
    {
        var trace = new List<string>();
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();

        dispatcher.AddListener<GuardEvent<Order>>(e => trace.Add($"guard:{e.Transition.Name}"));
        dispatcher.AddListener<LeaveEvent<Order>>(e => trace.Add($"leave:{e.Place}"));
        dispatcher.AddListener<TransitionEvent<Order>>(e => trace.Add($"transition:{e.Transition.Name}"));
        dispatcher.AddListener<EnterEvent<Order>>(e =>
        {
            trace.Add($"enter:{e.Place}");
            if (e.Place == "paid")
                trace.Add("filtered:enter:paid");
        });
        dispatcher.AddListener<EnteredEvent<Order>>(e => trace.Add($"entered:{e.Place}"));
        dispatcher.AddListener<TransitionCompletedEvent<Order>>(e => trace.Add($"completed:{e.Transition.Name}:{e.FromState}->{e.ToState}"));
        dispatcher.AddListener<AnnounceEvent<Order>>(e => trace.Add($"announce:{e.Transition.Name}"));

        var sm = new StateMachine<Order>("checkout", o => o.State, (o, s) => o.State = s, dispatcher)
            .AddTransition("pay", "draft", "paid")
            .AddTransition("ship", "paid", "shipped");

        var order = new Order();
        await sm.ApplyAsync(order, "pay", new Dictionary<string, object?> { ["gateway"] = "stripe" });

        Assert.Equal(
            [
                "guard:pay",
                "leave:draft",
                "transition:pay",
                "enter:paid",
                "filtered:enter:paid",
                "entered:paid",
                "completed:pay:draft->paid",
                "guard:ship",
                "announce:ship"
            ],
            trace);
    }

    [Fact]
    public async Task Workflow_NoAnnounceContextKey_SuppressesAnnounceEvents()
    {
        var announced = false;
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        dispatcher.AddListener<AnnounceEvent<Order>>(_ => announced = true);

        var sm = new StateMachine<Order>("checkout", o => o.State, (o, s) => o.State = s, dispatcher)
            .AddTransition("pay", "draft", "paid")
            .AddTransition("ship", "paid", "shipped");

        var order = new Order();
        await sm.ApplyAsync(order, "pay", new Dictionary<string, object?> { [WorkflowContextKeys.NoAnnounce] = true });

        Assert.False(announced);
    }

    [Fact]
    public async Task Workflow_GuardBlockers_ThrowsNotEnabledTransitionExceptionWithReason()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        dispatcher.AddListener<GuardEvent<Order>>(e =>
        {
            if (!e.Subject.IsPaid)
            {
                e.AddTransitionBlocker(new TransitionBlocker("Invoice has not been paid yet.", "UNPAID"));
            }
        });

        var sm = new StateMachine<Order>("checkout", o => o.State, (o, s) => o.State = s, dispatcher)
            .AddTransition("ship", "draft", "shipped");

        var order = new Order { IsPaid = false };

        var blockers = await sm.BuildTransitionBlockerListAsync(order, "ship");
        var blocker = Assert.Single(blockers);
        Assert.Equal("UNPAID", blocker.Code);
        Assert.Equal("Invoice has not been paid yet.", blocker.Message);

        var ex = await Assert.ThrowsAsync<NotEnabledTransitionException>(() => sm.ApplyAsync(order, "ship"));
        Assert.IsAssignableFrom<TransitionNotAllowedException>(ex);
        Assert.IsAssignableFrom<IWorkflowException>(ex);
        Assert.Contains("Invoice has not been paid yet.", ex.Message);
    }

    [Fact]
    public async Task Workflow_UndefinedTransition_ThrowsUndefinedTransitionException()
    {
        var sm = new StateMachine<Order>("checkout", o => o.State, (o, s) => o.State = s)
            .AddTransition("pay", "draft", "paid");

        var order = new Order();
        var ex = await Assert.ThrowsAsync<UndefinedTransitionException>(() => sm.ApplyAsync(order, "non_existent"));
        Assert.Equal("checkout", ex.WorkflowName);
        Assert.Equal("non_existent", ex.TransitionName);
    }

    [Fact]
    public async Task MethodMarkingStore_SupportsSingleStringAndMultiListProperties()
    {
        var singleDef = new DefinitionBuilder()
            .SetInitialPlaces("new")
            .AddTransition("open", "new", "open")
            .Build();

        var singleStore = new MethodMarkingStore<Article>(singleState: true, propertyName: nameof(Article.Marking));
        var singleWf = new StateMachine<Article>("article_single", singleDef, singleStore);

        var a1 = new Article();
        Assert.Equal("new", singleWf.GetMarking(a1));
        await singleWf.ApplyAsync(a1, "open");
        Assert.Equal("open", a1.Marking);

        var multiDef = new DefinitionBuilder()
            .SetInitialPlaces("a")
            .AddTransition("fork", ["a"], ["b", "c"])
            .Build();

        var multiStore = new MethodMarkingStore<Article>(singleState: false, propertyName: nameof(Article.PlaceList));
        var multiWf = new Workflow<Article>("article_multi", multiDef, multiStore);

        var a2 = new Article();
        await multiWf.ApplyAsync(a2, "fork");
        Assert.Equal(["b", "c"], a2.PlaceList);
    }

    [Fact]
    public void Validators_EnforceSinglePlaceInvariantsOnStateMachine()
    {
        var multiTargetDef = new DefinitionBuilder()
            .SetInitialPlaces("start")
            .AddTransition("fork", ["start"], ["left", "right"])
            .Build();

        var smValidator = new StateMachineValidator();
        Assert.Throws<WorkflowDefinitionException>(() => smValidator.Validate(multiTargetDef, "invalid_sm"));

        var wfValidator = new DefinitionValidator();
        wfValidator.Validate(multiTargetDef, "valid_petri_wf");
    }

    [Fact]
    public void MetadataStore_StoresAndRetrievesWorkflowPlaceAndTransitionMetadata()
    {
        var transition = new Transition("publish", ["draft"], ["published"]);
        var store = new InMemoryMetadataStore(
            workflowMetadata: new Dictionary<string, object?> { ["version"] = 2 },
            placesMetadata: new Dictionary<string, IReadOnlyDictionary<string, object?>>
            {
                ["published"] = new Dictionary<string, object?> { ["color"] = "green" }
            },
            transitionsMetadata: new Dictionary<Transition, IReadOnlyDictionary<string, object?>>
            {
                [transition] = new Dictionary<string, object?> { ["icon"] = "check" }
            });

        var def = new DefinitionBuilder()
            .SetMetadataStore(store)
            .AddTransition(transition)
            .Build();

        Assert.Equal(2, def.MetadataStore.GetWorkflowMetadata()["version"]);
        Assert.Equal("green", def.MetadataStore.GetPlaceMetadata("published")["color"]);
        Assert.Equal("check", def.MetadataStore.GetTransitionMetadata(transition)["icon"]);
        Assert.Empty(def.MetadataStore.GetPlaceMetadata("draft"));
    }

    [Fact]
    public void WorkflowRegistry_ResolvesBySubjectTypeAndWorkflowName()
    {
        var registry = new WorkflowRegistry();
        var sm1 = new StateMachine<Order>("order_primary", o => o.State, (o, s) => o.State = s)
            .AddTransition("submit", "draft", "submitted");
        var sm2 = new StateMachine<Order>("order_secondary", o => o.State, (o, s) => o.State = s)
            .AddTransition("archive", "draft", "archived");

        registry.AddWorkflow(sm1);
        var order = new Order();

        Assert.True(registry.Has(order));
        Assert.False(registry.Has(new UnrelatedSubject()));
        Assert.Same(sm1, registry.Get(order));

        registry.AddWorkflow(sm2);
        Assert.Equal(2, registry.All(order).Count);
        Assert.Throws<InvalidArgumentException>(() => registry.Get(order));
        Assert.Same(sm2, registry.Get(order, "order_secondary"));
    }

    [Fact]
    public void Dumpers_RenderMermaidAndGraphvizDiagramsWithCurrentMarking()
    {
        var def = new DefinitionBuilder()
            .SetInitialPlaces("draft")
            .AddTransition("publish", "draft", "published")
            .Build();

        var marking = new Marking(["published"]);

        var mermaid = new MermaidDumper(isStateMachine: true).Dump(def, marking, "blog");
        Assert.Contains("title: blog", mermaid);
        Assert.Contains("place0([draft])", mermaid);
        Assert.Contains("place0 -->|publish| place1", mermaid);
        Assert.Contains("style place1 fill:#2e7d32", mermaid);

        var dot = new GraphvizDumper(isStateMachine: true).Dump(def, marking, "blog");
        Assert.Contains("digraph \"blog\"", dot);
        Assert.Contains("place_0 -> place_1 [label=\"publish\"];", dot);
        Assert.Contains("fillcolor=\"#c8e6c9\"", dot);
    }

    [Fact]
    public async Task StateMachine_ConcurrentCanAndApply_IsThreadSafe()
    {
        var sm = new StateMachine<Order>("order", o => o.State, (o, s) => o.State = s)
            .AddTransition("submit", "draft", "submitted")
            .AddTransition("approve", "submitted", "approved");

        var tasks = Enumerable.Range(0, 32).Select(async _ =>
        {
            var order = new Order();
            Assert.True(await sm.CanAsync(order, "submit"));
            await sm.ApplyAsync(order, "submit");
            await sm.ApplyAsync(order, "approve");
            Assert.Equal("approved", order.State);
        });

        await Task.WhenAll(tasks);
    }
}
