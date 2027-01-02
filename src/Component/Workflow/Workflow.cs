using Orchestra.Component.Workflow.Event;
using Orchestra.Component.Workflow.Exception;
using Orchestra.Component.Workflow.MarkingStore;
using Orchestra.Component.Workflow.Validator;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow;

public class Workflow<TSubject> : IWorkflow<TSubject>
{
    private readonly Lock _definitionLock = new();
    private Definition _definition;
    private readonly IMarkingStore<TSubject> _markingStore;
    private readonly IEventDispatcher? _dispatcher;

    public string Name { get; }
    public Type SubjectType => typeof(TSubject);

    public Definition Definition
    {
        get
        {
            lock (_definitionLock)
                return _definition;
        }
    }

    public IMetadataStore MetadataStore => Definition.MetadataStore;

    public Workflow(
        string name,
        Definition definition,
        IMarkingStore<TSubject>? markingStore = null,
        IEventDispatcher? dispatcher = null,
        IWorkflowValidator? validator = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(definition);

        (validator ?? new DefinitionValidator()).Validate(definition, name);

        Name = name;
        _definition = definition;
        _markingStore = markingStore ?? new MethodMarkingStore<TSubject>(singleState: false);
        _dispatcher = dispatcher;
    }

    protected void UpdateDefinition(Definition definition, IWorkflowValidator validator)
    {
        ArgumentNullException.ThrowIfNull(definition);
        validator.Validate(definition, Name);
        lock (_definitionLock)
            _definition = definition;
    }

    public Marking GetPetriMarking(TSubject subject)
    {
        ArgumentNullException.ThrowIfNull(subject);
        var definition = Definition;
        var marking = _markingStore.GetMarking(subject);

        if (marking.Places.Count == 0)
        {
            foreach (var initial in definition.InitialPlaces)
                marking.Mark(initial);

            if (marking.Places.Count > 0)
                _markingStore.SetMarking(subject, marking);
        }
        else
        {
            foreach (var place in marking.Places.Keys)
            {
                if (!definition.HasPlace(place))
                {
                    throw new LogicException(
                        $"Place \"{place}\" on subject of workflow \"{Name}\" is not defined in the workflow definition.");
                }
            }
        }

        return marking;
    }

    public string GetMarking(TSubject subject)
    {
        var marking = GetPetriMarking(subject);
        return marking.Places.Count switch
        {
            0 => string.Empty,
            1 => marking.GetSinglePlace(),
            _ => string.Join(", ", marking.Places.Keys)
        };
    }

    public bool Can(TSubject subject, string transitionName)
        => CanAsync(subject, transitionName).GetAwaiter().GetResult();

    public async Task<bool> CanAsync(
        TSubject subject,
        string transitionName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(subject);
        if (string.IsNullOrWhiteSpace(transitionName))
            return false;

        var definition = Definition;
        var marking = GetPetriMarking(subject);

        foreach (var transition in definition.Transitions)
        {
            if (!transition.Name.Equals(transitionName, StringComparison.Ordinal))
                continue;

            var blockers = await BuildTransitionBlockerListAsync(
                subject,
                marking,
                transition,
                definition.MetadataStore,
                context: null,
                cancellationToken).ConfigureAwait(false);

            if (blockers.IsEmpty)
                return true;
        }

        return false;
    }

    public Transition? GetEnabledTransition(TSubject subject, string transitionName)
    {
        ArgumentNullException.ThrowIfNull(subject);
        if (string.IsNullOrWhiteSpace(transitionName))
            return null;

        var definition = Definition;
        var marking = GetPetriMarking(subject);

        foreach (var transition in definition.Transitions)
        {
            if (!transition.Name.Equals(transitionName, StringComparison.Ordinal))
                continue;

            var blockers = BuildTransitionBlockerListAsync(
                subject,
                marking,
                transition,
                definition.MetadataStore,
                context: null,
                CancellationToken.None).GetAwaiter().GetResult();

            if (blockers.IsEmpty)
                return transition;
        }

        return null;
    }

    public IReadOnlyList<Transition> GetEnabledTransitions(TSubject subject)
        => GetEnabledTransitionsAsync(subject).GetAwaiter().GetResult();

    public async Task<IReadOnlyList<Transition>> GetEnabledTransitionsAsync(
        TSubject subject,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(subject);

        var definition = Definition;
        var marking = GetPetriMarking(subject);
        var enabled = new List<Transition>();

        foreach (var transition in definition.Transitions)
        {
            var blockers = await BuildTransitionBlockerListAsync(
                subject,
                marking,
                transition,
                definition.MetadataStore,
                context: null,
                cancellationToken).ConfigureAwait(false);

            if (blockers.IsEmpty)
                enabled.Add(transition);
        }

        return enabled;
    }

    public async Task<TransitionBlockerList> BuildTransitionBlockerListAsync(
        TSubject subject,
        string transitionName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(transitionName);

        var definition = Definition;
        var marking = GetPetriMarking(subject);
        TransitionBlockerList? lastBlockers = null;
        var foundDefinition = false;

        foreach (var transition in definition.Transitions)
        {
            if (!transition.Name.Equals(transitionName, StringComparison.Ordinal))
                continue;

            foundDefinition = true;
            var blockers = await BuildTransitionBlockerListAsync(
                subject,
                marking,
                transition,
                definition.MetadataStore,
                context: null,
                cancellationToken).ConfigureAwait(false);

            if (blockers.IsEmpty)
                return blockers;

            lastBlockers = blockers;
        }

        if (!foundDefinition)
            throw new UndefinedTransitionException(Name, transitionName);

        return lastBlockers ?? new TransitionBlockerList();
    }

    public Task ApplyAsync(TSubject subject, string transitionName, CancellationToken cancellationToken = default)
        => ApplyAsync(subject, transitionName, context: null, cancellationToken);

    public async Task<Marking> ApplyAsync(
        TSubject subject,
        string transitionName,
        IReadOnlyDictionary<string, object?>? context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(transitionName);

        var definition = Definition;
        var marking = GetPetriMarking(subject);
        var previousStateLabel = FormatMarking(marking);

        var mutableContext = context is null
            ? new Dictionary<string, object?>(StringComparer.Ordinal)
            : new Dictionary<string, object?>(context, StringComparer.Ordinal);

        var transitionExist = false;
        var approvedTransitions = new List<Transition>();
        TransitionBlockerList? firstBlockers = null;

        foreach (var transition in definition.Transitions)
        {
            if (!transition.Name.Equals(transitionName, StringComparison.Ordinal))
                continue;

            transitionExist = true;
            var blockers = await BuildTransitionBlockerListAsync(
                subject,
                marking,
                transition,
                definition.MetadataStore,
                mutableContext,
                cancellationToken).ConfigureAwait(false);

            if (blockers.IsEmpty)
                approvedTransitions.Add(transition);
            else
                firstBlockers ??= blockers;
        }

        if (!transitionExist)
            throw new UndefinedTransitionException(Name, transitionName);

        if (approvedTransitions.Count == 0)
        {
            var reason = firstBlockers?.FirstOrDefault()?.Message;
            throw new NotEnabledTransitionException(Name, transitionName, previousStateLabel, reason);
        }

        foreach (var transition in approvedTransitions)
        {
            await LeaveAsync(subject, marking, transition, definition.MetadataStore, mutableContext, cancellationToken).ConfigureAwait(false);
            await TransitionAsync(subject, marking, transition, definition.MetadataStore, mutableContext, cancellationToken).ConfigureAwait(false);
            await EnterAsync(subject, marking, transition, definition.MetadataStore, mutableContext, cancellationToken).ConfigureAwait(false);

            _markingStore.SetMarking(subject, marking, mutableContext);

            await EnteredAsync(subject, marking, transition, definition.MetadataStore, mutableContext, cancellationToken).ConfigureAwait(false);
            await CompletedAsync(subject, marking, transition, previousStateLabel, definition.MetadataStore, mutableContext, cancellationToken).ConfigureAwait(false);

            var suppressAnnounce = mutableContext.TryGetValue(WorkflowContextKeys.NoAnnounce, out var flag) && flag is true;
            if (!suppressAnnounce)
            {
                await AnnounceAsync(subject, marking, transition, definition, mutableContext, cancellationToken).ConfigureAwait(false);
            }
        }

        marking.Context = mutableContext;
        return marking;
    }

    private async Task<TransitionBlockerList> BuildTransitionBlockerListAsync(
        TSubject subject,
        Marking marking,
        Transition transition,
        IMetadataStore metadataStore,
        IDictionary<string, object?>? context,
        CancellationToken cancellationToken)
    {
        var blockers = new TransitionBlockerList();

        foreach (var from in transition.Froms)
        {
            if (!marking.Has(from))
            {
                blockers.Add(TransitionBlocker.CreateBlockedByMarking(marking));
                return blockers;
            }
        }

        if (_dispatcher is not null)
        {
            var guardEvent = new GuardEvent<TSubject>(Name, subject, marking, transition, metadataStore, context);
            await _dispatcher.DispatchAsync(guardEvent, cancellationToken).ConfigureAwait(false);

            foreach (var blocker in guardEvent.TransitionBlockerList)
                blockers.Add(blocker);
        }

        return blockers;
    }

    private async Task LeaveAsync(
        TSubject subject,
        Marking marking,
        Transition transition,
        IMetadataStore metadataStore,
        IDictionary<string, object?> context,
        CancellationToken cancellationToken)
    {
        foreach (var place in transition.Froms)
        {
            marking.Unmark(place);

            if (_dispatcher is not null)
            {
                var leaveEvent = new LeaveEvent<TSubject>(Name, subject, marking, transition, place, metadataStore, context);
                await _dispatcher.DispatchAsync(leaveEvent, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task TransitionAsync(
        TSubject subject,
        Marking marking,
        Transition transition,
        IMetadataStore metadataStore,
        IDictionary<string, object?> context,
        CancellationToken cancellationToken)
    {
        if (_dispatcher is null)
            return;

        var transitionEvent = new TransitionEvent<TSubject>(Name, subject, marking, transition, metadataStore, context);
        await _dispatcher.DispatchAsync(transitionEvent, cancellationToken).ConfigureAwait(false);
    }

    private async Task EnterAsync(
        TSubject subject,
        Marking marking,
        Transition transition,
        IMetadataStore metadataStore,
        IDictionary<string, object?> context,
        CancellationToken cancellationToken)
    {
        foreach (var place in transition.Tos)
        {
            if (_dispatcher is not null)
            {
                var enterEvent = new EnterEvent<TSubject>(Name, subject, marking, transition, place, metadataStore, context);
                await _dispatcher.DispatchAsync(enterEvent, cancellationToken).ConfigureAwait(false);
            }

            marking.Mark(place);
        }
    }

    private async Task EnteredAsync(
        TSubject subject,
        Marking marking,
        Transition transition,
        IMetadataStore metadataStore,
        IDictionary<string, object?> context,
        CancellationToken cancellationToken)
    {
        if (_dispatcher is null)
            return;

        foreach (var place in transition.Tos)
        {
            var enteredEvent = new EnteredEvent<TSubject>(Name, subject, marking, transition, place, metadataStore, context);
            await _dispatcher.DispatchAsync(enteredEvent, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task CompletedAsync(
        TSubject subject,
        Marking marking,
        Transition transition,
        string previousStateLabel,
        IMetadataStore metadataStore,
        IDictionary<string, object?> context,
        CancellationToken cancellationToken)
    {
        if (_dispatcher is null)
            return;

        var completedEvent = new TransitionCompletedEvent<TSubject>(
            Name,
            subject,
            marking,
            transition,
            previousStateLabel,
            metadataStore,
            context);

        await _dispatcher.DispatchAsync(completedEvent, cancellationToken).ConfigureAwait(false);
    }

    private async Task AnnounceAsync(
        TSubject subject,
        Marking marking,
        Transition completedTransition,
        Definition definition,
        IDictionary<string, object?> context,
        CancellationToken cancellationToken)
    {
        if (_dispatcher is null)
            return;

        foreach (var candidate in definition.Transitions)
        {
            var blockers = await BuildTransitionBlockerListAsync(
                subject,
                marking,
                candidate,
                definition.MetadataStore,
                context,
                cancellationToken).ConfigureAwait(false);

            if (blockers.IsEmpty)
            {
                var candidateAnnounce = new AnnounceEvent<TSubject>(Name, subject, marking, candidate, definition.MetadataStore, context);
                await _dispatcher.DispatchAsync(candidateAnnounce, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static string FormatMarking(Marking marking)
        => marking.Places.Count switch
        {
            0 => string.Empty,
            1 => marking.GetSinglePlace(),
            _ => string.Join(", ", marking.Places.Keys)
        };
}
