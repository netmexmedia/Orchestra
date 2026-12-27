using System.Reflection;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Security.Authentication;
using Orchestra.Component.Security.Core;
using Orchestra.Component.Security.Exception;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authorization;

public sealed class FirewallListener(
    IEnumerable<IAuthenticator> authenticators,
    SecurityContext securityContext,
    IReadOnlyList<FirewallConfig>? firewalls = null,
    IReadOnlyList<AccessControlRule>? accessControlRules = null,
    ICsrfTokenManager? csrfTokenManager = null) : IEventSubscriber
{
    public const string UserAttributeKey = SecurityKeys.UserAttribute;

    public IEnumerable<EventSubscription> GetSubscribedEvents()
        =>
        [
            new EventSubscription(typeof(RequestEvent), (evt, ct) => OnKernelRequestAsync((RequestEvent)evt, ct), SecurityKeys.FirewallRequestPriority),
            new EventSubscription(typeof(ControllerEvent), (evt, _) =>
            {
                OnKernelController((ControllerEvent)evt);
                return Task.CompletedTask;
            }, SecurityKeys.FirewallControllerPriority)
        ];

    public Task OnKernelRequestAsync(RequestEvent @event)
        => OnKernelRequestAsync(@event, CancellationToken.None);

    public async Task OnKernelRequestAsync(RequestEvent @event, CancellationToken cancellationToken)
    {
        if (!@event.IsMainRequest)
            return;

        var path = @event.Request.PathInfo;
        var matchedFirewall = firewalls?.FirstOrDefault(f => f.Pattern.IsMatch(path));

        if (matchedFirewall is { SecurityEnabled: false })
            return;

        securityContext.CurrentUser = null;

        foreach (var authenticator in authenticators)
        {
            if (!authenticator.Supports(@event.Request))
                continue;

            var user = await authenticator.AuthenticateAsync(@event.Request, cancellationToken);
            if (user is not null)
            {
                securityContext.CurrentUser = user;
                @event.Request.Attributes.Set(UserAttributeKey, user);

                if (matchedFirewall is not { Stateless: true } && @event.Request.Session is not null)
                {
                    @event.Request.Session.Set(SecurityKeys.SessionUserId, user.UserIdentifier);
                    @event.Request.Session.Set(SecurityKeys.SessionUser, user);
                }

                break;
            }
        }

        if (accessControlRules is not null)
        {
            foreach (var rule in accessControlRules)
            {
                if (!rule.PathPattern.IsMatch(path))
                    continue;

                var allowsPublic = rule.Roles.Contains(SecurityKeys.PublicAccess, StringComparer.OrdinalIgnoreCase);
                if (!allowsPublic && securityContext.CurrentUser is null)
                    throw new AuthenticationException($"Authentication required for path \"{path}\".");

                if (rule.Roles.Count > 0 && !rule.Roles.Any(r => securityContext.IsGranted(r, @event.Request)))
                    throw new AccessDeniedException($"Access denied for path \"{path}\".");

                break;
            }
        }
    }

    public void OnKernelController(ControllerEvent @event)
    {
        ValidateCsrfAttributes(@event);

        var grants = @event.ControllerInstance.GetType().GetCustomAttributes<IsGrantedAttribute>(inherit: true)
            .Concat(@event.ControllerMethod.GetCustomAttributes<IsGrantedAttribute>(inherit: true))
            .ToList();

        if (grants.Count == 0)
            return;

        foreach (var grant in grants)
        {
            var isPublic = string.Equals(grant.Attribute, SecurityKeys.PublicAccess, StringComparison.OrdinalIgnoreCase);
            if (!isPublic && securityContext.CurrentUser is null)
                throw new AuthenticationException("Authentication is required to access this resource.");

            var subject = ResolveSubject(@event.Request, grant.SubjectParameterName);
            if (!securityContext.IsGranted(grant.Attribute, subject))
                throw new AccessDeniedException(grant.Message ?? $"Access denied. Required: {grant.Attribute}.");
        }
    }

    private void ValidateCsrfAttributes(ControllerEvent @event)
    {
        var csrfAttrs = @event.ControllerInstance.GetType().GetCustomAttributes<ValidateCsrfTokenAttribute>(inherit: true)
            .Concat(@event.ControllerMethod.GetCustomAttributes<ValidateCsrfTokenAttribute>(inherit: true))
            .ToList();

        if (csrfAttrs.Count == 0)
            return;

        if (@event.Request.IsMethod(HttpMethods.Get) || @event.Request.IsMethod(HttpMethods.Head) || @event.Request.IsMethod(HttpMethods.Options))
            return;

        if (csrfTokenManager is null)
            throw new SecurityConfigurationException("ICsrfTokenManager is not configured for [ValidateCsrfToken].");

        foreach (var attr in csrfAttrs)
        {
            var submitted = @event.Request.Post.Get<string>(attr.FieldName)
                            ?? @event.Request.Headers.Get<string>(attr.HeaderName)
                            ?? @event.Request.Query.Get<string>(attr.FieldName)
                            ?? string.Empty;

            if (!csrfTokenManager.IsTokenValid(new CsrfToken(attr.TokenId, submitted)))
                throw new InvalidCsrfTokenException($"Invalid CSRF token for \"{attr.TokenId}\".");
        }
    }

    private static object? ResolveSubject(Request request, string? subjectParameterName)
    {
        if (string.IsNullOrWhiteSpace(subjectParameterName))
            return null;

        if (request.Attributes.Has(subjectParameterName))
            return request.Attributes.Get(subjectParameterName);

        if (request.Query.Has(subjectParameterName))
            return request.Query.Get(subjectParameterName);

        return null;
    }
}
