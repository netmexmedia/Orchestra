using System.Reflection;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Security.Authentication;
using Orchestra.Component.Security.Core;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authorization;

public class FirewallListener(
    IEnumerable<IAuthenticator> authenticators,
    SecurityContext securityContext) : IEventSubscriber
{
    public const string UserAttributeKey = "_security.user";

    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<RequestEvent>(OnKernelRequestAsync, priority: 8);
        yield return EventSubscription.For<ControllerEvent>(OnKernelController, priority: 0);
    }

    private async Task OnKernelRequestAsync(RequestEvent @event, CancellationToken cancellationToken)
    {
        @event.Request.Attributes.Remove(UserAttributeKey);
        securityContext.User = null;

        foreach (var authenticator in authenticators)
        {
            if (!authenticator.Supports(@event.Request))
                continue;

            var user = await authenticator.AuthenticateAsync(@event.Request, cancellationToken);
            @event.Request.Attributes.Set(UserAttributeKey, user);
            securityContext.User = user;
            break;
        }
    }

    private void OnKernelController(ControllerEvent @event)
    {
        var user = @event.Request.Attributes.Get<IUser>(UserAttributeKey);
        securityContext.User = user;

        var classGrants = @event.ControllerInstance.GetType().GetCustomAttributes<IsGrantedAttribute>();
        var methodGrants = @event.ControllerMethod.GetCustomAttributes<IsGrantedAttribute>();
        var allGrants = classGrants.Concat(methodGrants).ToList();

        if (allGrants.Count == 0)
            return;

        if (user is null)
        {
            throw new AuthenticationException("Full authentication is required to access this resource.");
        }

        foreach (var grant in allGrants)
        {
            if (!user.Roles.Contains(grant.Role, StringComparer.OrdinalIgnoreCase))
            {
                throw new AccessDeniedException($"Access Denied: Missing required role \"{grant.Role}\".");
            }
        }
    }
}
