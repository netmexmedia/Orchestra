using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;
using Orchestra.Contracts.Validator;
using Orchestra.Contracts.Validator.Exception;

namespace Orchestra.Component.Messenger.Middleware;

public sealed class ValidationMiddleware(IValidator validator) : IMiddleware
{
    private readonly IValidator _validator = validator ?? throw new ArgumentNullException(nameof(validator));

    public Task<Envelope> HandleAsync(Envelope envelope, MiddlewareNext next, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(next);

        var groups = envelope.Last<ValidationStamp>()?.Groups;
        var violations = _validator.Validate(envelope.Message, groups: groups);

        if (violations.Count > 0)
            throw new ValidationFailedException(violations);

        return next(envelope, cancellationToken);
    }
}