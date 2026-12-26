using System.Reflection;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Security.Authentication;
using Orchestra.Component.Security.Core;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authorization;

public sealed class FirewallListener(
    IEnumerable<IAuthenticator> authenticators,
    SecurityContext securityContext,
    IReadOnlyList<FirewallConfig>? firewalls = null,
    IReadOnlyList<AccessControlRule>? accessControlRules = null) : IEventSubscriber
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

                if (securityContext.CurrentUser is null)
                    throw new AuthenticationException($"Authentication required for path \"{path}\".");

                if (rule.Roles.Count > 0 && !rule.Roles.Any(securityContext.IsGranted))
                    throw new AccessDeniedException($"Access denied for path \"{path}\".");

                break;
            }
        }
    }

    public void OnKernelController(ControllerEvent @event)
    {
        var grants = @event.ControllerInstance.GetType().GetCustomAttributes<IsGrantedAttribute>(inherit: true)
            .Concat(@event.ControllerMethod.GetCustomAttributes<IsGrantedAttribute>(inherit: true))
            .ToList();

        if (grants.Count == 0)
            return;

        if (securityContext.CurrentUser is null)
            throw new AuthenticationException("Authentication is required to access this resource.");

        foreach (var grant in grants)
        {
            if (!securityContext.IsGranted(grant.Role))
                throw new AccessDeniedException($"Access denied. Required role: {grant.Role}.");
        }
    }
}
