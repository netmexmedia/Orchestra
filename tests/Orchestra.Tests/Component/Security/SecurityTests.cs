using System.Text.RegularExpressions;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpFoundation.Session;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Security;
using Orchestra.Component.Security.Authentication;
using Orchestra.Component.Security.Authorization;
using Orchestra.Component.Security.Core;
using Orchestra.Component.Security.Exception;
using Orchestra.Contracts.Security;

namespace Orchestra.Tests.Component.Security;

public class SecurityTests
{
    private sealed record TestUser(string UserIdentifier, IReadOnlyList<string> Roles) : IUser;

    private sealed class HeaderTokenAuthenticator : IAuthenticator
    {
        public bool Supports(Request request) => request.Headers.Has("X-Auth-User");

        public Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
        {
            var id = request.Headers.Get<string>("X-Auth-User")!;
            var roles = id == "admin" ? new[] { "ROLE_ADMIN" } : new[] { "ROLE_USER" };
            return Task.FromResult<IUser>(new TestUser(id, roles));
        }
    }

    private sealed class AdminController
    {
        [IsGranted("ROLE_ADMIN")]
        public string Dashboard([CurrentUser] IUser user) => $"Welcome {user.UserIdentifier}";
    }

    [Fact]
    public void RoleHierarchy_And_SecurityContext_ResolvesTransitiveRoles()
    {
        var hierarchy = new RoleHierarchy(new Dictionary<string, IReadOnlyList<string>>
        {
            ["ROLE_SUPER_ADMIN"] = ["ROLE_ADMIN"],
            ["ROLE_ADMIN"] = ["ROLE_USER"]
        });

        var context = new SecurityContext(hierarchy);
        Assert.False(context.IsGranted("ROLE_USER"));

        context.User = new TestUser("root", ["ROLE_SUPER_ADMIN"]);
        Assert.True(context.IsGranted("ROLE_SUPER_ADMIN"));
        Assert.True(context.IsGranted("ROLE_ADMIN"));
        Assert.True(context.IsGranted("ROLE_USER"));
        Assert.False(context.IsGranted("ROLE_UNKNOWN"));
    }

    [Fact]
    public async Task FirewallListener_AuthenticatesUser_And_PersistsIntoSession()
    {
        var context = new SecurityContext();
        var firewall = new FirewallListener(
            [new HeaderTokenAuthenticator(), new SessionAuthenticator()],
            context,
            [new FirewallConfig("main", new Regex("^/"), SecurityEnabled: true, Stateless: false)],
            [new AccessControlRule(new Regex("^/admin"), ["ROLE_ADMIN"])]);

        var session = new InMemorySession();
        var request = Request.Create("/admin/panel", headers: new Dictionary<string, object?> { ["X-Auth-User"] = "admin" });
        request.Session = session;

        await firewall.OnKernelRequestAsync(new RequestEvent(request));

        Assert.NotNull(context.CurrentUser);
        Assert.Equal("admin", context.CurrentUser!.UserIdentifier);
        Assert.True(session.Has(SecurityKeys.SessionUser));

        // Subsequent request authenticated purely from session
        var secondReq = Request.Create("/admin/panel");
        secondReq.Session = session;
        await firewall.OnKernelRequestAsync(new RequestEvent(secondReq));
        Assert.Equal("admin", context.CurrentUser!.UserIdentifier);
    }

    [Fact]
    public async Task FirewallListener_ThrowsAuthenticationOrAccessDenied_OnAccessControlRules()
    {
        var context = new SecurityContext();
        var firewall = new FirewallListener(
            [new HeaderTokenAuthenticator()],
            context,
            accessControlRules: [new AccessControlRule(new Regex("^/admin"), ["ROLE_ADMIN"])]);

        await Assert.ThrowsAsync<AuthenticationException>(
            () => firewall.OnKernelRequestAsync(new RequestEvent(Request.Create("/admin"))));

        var userReq = Request.Create("/admin", headers: new Dictionary<string, object?> { ["X-Auth-User"] = "alice" });
        await Assert.ThrowsAsync<AccessDeniedException>(
            () => firewall.OnKernelRequestAsync(new RequestEvent(userReq)));
    }

    [Fact]
    public void FirewallListener_EnforcesIsGrantedAttribute_And_ResolvesCurrentUser()
    {
        var context = new SecurityContext();
        var firewall = new FirewallListener([], context);
        var controller = new AdminController();
        var method = typeof(AdminController).GetMethod(nameof(AdminController.Dashboard))!;
        var request = Request.Create("/dashboard");

        Assert.Throws<AuthenticationException>(() => firewall.OnKernelController(new ControllerEvent(request, controller, method)));

        context.CurrentUser = new TestUser("bob", ["ROLE_USER"]);
        Assert.Throws<AccessDeniedException>(() => firewall.OnKernelController(new ControllerEvent(request, controller, method)));

        var admin = new TestUser("ada", ["ROLE_ADMIN"]);
        context.CurrentUser = admin;
        request.Attributes.Set(FirewallListener.UserAttributeKey, admin);
        firewall.OnKernelController(new ControllerEvent(request, controller, method));

        var resolver = new CurrentUserValueResolver();
        var param = method.GetParameters()[0];
        Assert.True(resolver.Supports(request, param));
        Assert.Same(admin, resolver.Resolve(request, param));

        var configEx = new SecurityConfigurationException("Invalid firewall");
        Assert.IsAssignableFrom<ISecurityException>(configEx);
    }
}
