using System.Reflection;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Security.Authentication;
using Orchestra.Component.Security.Core;
using Orchestra.Component.Security.Event;
using Orchestra.Component.Security.Exception;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Authorization;

public sealed class FirewallListener(
    IEnumerable<IAuthenticator> authenticators,
    SecurityContext securityContext,
    IReadOnlyList<FirewallConfig>? firewalls = null,
    IReadOnlyList<AccessControlRule>? accessControlRules = null,
    ICsrfTokenManager? csrfTokenManager = null,
    IEventDispatcher? eventDispatcher = null,
    IAuthenticationEntryPoint? entryPoint = null,
    IAccessDeniedHandler? accessDeniedHandler = null) : IEventSubscriber
{
    public const string UserAttributeKey = SecurityKeys.UserAttribute;
    public const string TokenAttributeKey = SecurityKeys.TokenAttribute;

    public IEnumerable<EventSubscription> GetSubscribedEvents()
        =>
        [
            new EventSubscription(typeof(RequestEvent), (evt, ct) => OnKernelRequestAsync((RequestEvent)evt, ct), SecurityKeys.FirewallRequestPriority),
            new EventSubscription(typeof(ControllerEvent), (evt, _) =>
            {
                OnKernelController((ControllerEvent)evt);
                return Task.CompletedTask;
            }, SecurityKeys.FirewallControllerPriority),
            new EventSubscription(typeof(ExceptionEvent), (evt, ct) => OnKernelExceptionAsync((ExceptionEvent)evt, ct), SecurityKeys.FirewallExceptionPriority)
        ];

    public Task OnKernelRequestAsync(RequestEvent @event)
        => OnKernelRequestAsync(@event, CancellationToken.None);

    public async Task OnKernelRequestAsync(RequestEvent @event, CancellationToken cancellationToken)
    {
        if (!@event.IsMainRequest)
            return;

        var path = @event.Request.PathInfo;
        var matchedFirewall = firewalls?.FirstOrDefault(f => f.Pattern.IsMatch(path));
        var firewallName = matchedFirewall?.Name ?? "main";

        if (matchedFirewall is { SecurityEnabled: false })
            return;

        securityContext.Token = null;
        @event.Request.Attributes.Remove(UserAttributeKey);
        @event.Request.Attributes.Remove(TokenAttributeKey);

        if (matchedFirewall?.LogoutPath is not null &&
            string.Equals(path, matchedFirewall.LogoutPath, StringComparison.OrdinalIgnoreCase))
        {
            await HandleLogoutAsync(@event, cancellationToken);
            return;
        }

        foreach (var authenticator in authenticators)
        {
            if (!authenticator.Supports(@event.Request))
                continue;

            try
            {
                var user = await authenticator.AuthenticateAsync(@event.Request, cancellationToken);
                var token = authenticator.CreateToken(user, firewallName);

                securityContext.Token = token;
                @event.Request.Attributes.Set(UserAttributeKey, user);
                @event.Request.Attributes.Set(TokenAttributeKey, token);

                if (matchedFirewall is not { Stateless: true } && @event.Request.Session is not null)
                {
                    if (authenticator is not SessionAuthenticator)
                        @event.Request.Session.Migrate();

                    @event.Request.Session.Set(SecurityKeys.SessionUserId, user.UserIdentifier);
                    @event.Request.Session.Set(SecurityKeys.SessionUser, user);
                }

                var authResponse = await authenticator.OnAuthenticationSuccessAsync(
                    @event.Request, token, firewallName, cancellationToken);

                if (eventDispatcher is not null)
                {
                    var loginSuccess = new LoginSuccessEvent(authenticator, token, @event.Request, authResponse, firewallName);
                    await eventDispatcher.DispatchAsync(loginSuccess, cancellationToken);
                    authResponse = loginSuccess.Response;
                }

                if (authResponse is not null)
                {
                    @event.SetResponse(authResponse);
                    return;
                }

                break;
            }
            catch (AuthenticationException authEx)
            {
                var failureResponse = await authenticator.OnAuthenticationFailureAsync(
                    @event.Request, authEx, cancellationToken);

                if (eventDispatcher is not null)
                {
                    var loginFailure = new LoginFailureEvent(authEx, authenticator, @event.Request, failureResponse, firewallName);
                    await eventDispatcher.DispatchAsync(loginFailure, cancellationToken);
                    failureResponse = loginFailure.Response;
                }

                if (failureResponse is not null)
                {
                    @event.SetResponse(failureResponse);
                    return;
                }

                throw;
            }
        }

        EnforceAccessControl(@event.Request, path);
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
                throw new AccessDeniedException(grant.Message ?? $"Access denied. Required: {grant.Attribute}.")
                {
                    Attributes = [grant.Attribute],
                    Subject = subject
                };
        }
    }

    public async Task OnKernelExceptionAsync(ExceptionEvent @event, CancellationToken cancellationToken = default)
    {
        if (@event.Throwable is AccessDeniedException accessDenied)
        {
            if (securityContext.CurrentUser is null && entryPoint is not null)
            {
                var response = await entryPoint.StartAsync(
                    @event.Request,
                    new AuthenticationException(accessDenied.Message),
                    cancellationToken);
                @event.SetResponse(response);
                return;
            }

            if (accessDeniedHandler is not null)
            {
                var handled = await accessDeniedHandler.HandleAsync(@event.Request, accessDenied, cancellationToken);
                if (handled is not null)
                    @event.SetResponse(handled);
            }
        }
        else if (@event.Throwable is AuthenticationException authEx && entryPoint is not null)
        {
            var response = await entryPoint.StartAsync(@event.Request, authEx, cancellationToken);
            @event.SetResponse(response);
        }
    }

    private async Task HandleLogoutAsync(RequestEvent @event, CancellationToken cancellationToken)
    {
        var currentToken = securityContext.Token;
        securityContext.Token = null;
        @event.Request.Attributes.Remove(UserAttributeKey);
        @event.Request.Attributes.Remove(TokenAttributeKey);

        if (@event.Request.Session is not null)
        {
            @event.Request.Session.Remove(SecurityKeys.SessionUser);
            @event.Request.Session.Remove(SecurityKeys.SessionUserId);
            @event.Request.Session.Migrate();
        }

        Response? logoutResponse = new RedirectResponse("/");
        if (eventDispatcher is not null)
        {
            var logoutEvent = new LogoutEvent(@event.Request, currentToken, logoutResponse);
            await eventDispatcher.DispatchAsync(logoutEvent, cancellationToken);
            logoutResponse = logoutEvent.Response;
        }

        if (logoutResponse is not null)
            @event.SetResponse(logoutResponse);
    }

    private void EnforceAccessControl(Request request, string path)
    {
        if (accessControlRules is null)
            return;

        foreach (var rule in accessControlRules)
        {
            if (!rule.PathPattern.IsMatch(path))
                continue;

            if (rule.Methods is { Count: > 0 } &&
                !rule.Methods.Contains(request.Method, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(rule.HostPattern) &&
                !string.Equals(request.Host, rule.HostPattern, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var allowsPublic = rule.Roles.Contains(SecurityKeys.PublicAccess, StringComparer.OrdinalIgnoreCase);
            if (!allowsPublic && securityContext.CurrentUser is null)
                throw new AuthenticationException($"Authentication required for path \"{path}\".");

            if (rule.Roles.Count > 0 && !rule.Roles.Any(r => securityContext.IsGranted(r, request)))
                throw new AccessDeniedException($"Access denied for path \"{path}\".")
                {
                    Attributes = rule.Roles,
                    Subject = request
                };

            break;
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
