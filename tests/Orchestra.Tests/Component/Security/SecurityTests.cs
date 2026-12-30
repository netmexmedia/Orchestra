using System.Text;
using Orchestra.Component.ExpressionLanguage;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpFoundation.Session;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Security;
using Orchestra.Component.Security.Authentication;
using Orchestra.Component.Security.Authentication.Passport;
using Orchestra.Component.Security.Authentication.Token;
using Orchestra.Component.Security.Authorization;
using Orchestra.Component.Security.Core;
using Orchestra.Component.Security.Csrf;
using Orchestra.Component.Security.Event;
using Orchestra.Component.Security.Exception;
using Orchestra.Component.Security.Hasher;
using Orchestra.Component.Security.User;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;
using AuthenticationException = Orchestra.Contracts.Security.Exception.AuthenticationException;
using AccessDeniedException = Orchestra.Contracts.Security.Exception.AccessDeniedException;

namespace Orchestra.Tests.Component.Security;

public class SecurityTests
{
    private sealed record TestUser(string UserIdentifier, IReadOnlyList<string> Roles) : IUser;

    public sealed record PostDocument(string Id, string AuthorId);

    public sealed class PostOwnerVoter : Voter<PostDocument>
    {
        protected override bool Supports(string attribute, object? subject)
            => attribute == "POST_EDIT" && subject is PostDocument;

        protected override bool VoteOnAttribute(string attribute, PostDocument subject, IUser? user)
            => user is not null && user.UserIdentifier == subject.AuthorId;
    }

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

    private sealed class ApiKeyPassportAuthenticator(
        IUserProvider userProvider,
        IUserChecker? userChecker = null)
        : AbstractAuthenticator(userProvider, userChecker: userChecker)
    {
        public override bool Supports(Request request) => request.Headers.Has("X-Api-Key");

        public override Task<Passport> AuthenticatePassportAsync(
            Request request,
            CancellationToken cancellationToken = default)
        {
            var key = request.Headers.Get<string>("X-Api-Key")!;
            var identifier = key == "secret-alice" ? "alice" : "unknown";
            return Task.FromResult<Passport>(new SelfValidatingPassport(new UserBadge(identifier)));
        }
    }

    private sealed class StubAccessTokenHandler : IAccessTokenHandler
    {
        public Task<string> GetUserIdentifierFromAsync(string accessToken, CancellationToken cancellationToken = default)
            => accessToken == "valid-token-123"
                ? Task.FromResult("alice")
                : throw new AuthenticationException("Invalid bearer token.");
    }

    private sealed class AdminController
    {
        [IsGranted("ROLE_ADMIN")]
        public string Dashboard([CurrentUser] IUser user) => $"Welcome {user.UserIdentifier}";

        public string OptionalUser([CurrentUser] IUser? user) => user?.UserIdentifier ?? "anon";

        public string TypedUser([CurrentUser] InMemoryUser user) => user.UserIdentifier;
    }

    private sealed class ProtectedController
    {
        [IsGranted("POST_EDIT", SubjectParameterName = "post")]
        [ValidateCsrfToken("edit_post")]
        public Response Edit() => new("edited");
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
    public async Task SecurityContext_IsolatesConcurrentAsyncFlows_AndSupportsReset()
    {
        var context = new SecurityContext();
        var barrier = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var taskA = Task.Run(async () =>
        {
            context.Reset();
            context.User = new TestUser("alice", ["ROLE_ADMIN"]);
            await barrier.Task;
            Assert.Equal("alice", context.User?.UserIdentifier);
            Assert.True(context.IsGranted("ROLE_ADMIN"));
            context.Reset();
            Assert.Null(context.User);
        });

        var taskB = Task.Run(async () =>
        {
            context.Reset();
            context.User = new TestUser("bob", ["ROLE_USER"]);
            barrier.SetResult();
            await Task.Yield();
            Assert.Equal("bob", context.User?.UserIdentifier);
            Assert.False(context.IsGranted("ROLE_ADMIN"));
        });

        await Task.WhenAll(taskA, taskB);
    }

    [Fact]
    public void PasswordHasher_And_MigratingPasswordHasher_VerifyAndDetectRehash()
    {
        var legacyHasher = new Pbkdf2PasswordHasher(iterations: 10_000);
        var strongHasher = new Pbkdf2PasswordHasher(iterations: 50_000);
        var migrating = new MigratingPasswordHasher(strongHasher, legacyHasher);

        var legacyHash = legacyHasher.Hash("SuperSecret!42");
        Assert.True(migrating.Verify(legacyHash, "SuperSecret!42"));
        Assert.False(migrating.Verify(legacyHash, "WrongPassword"));
        Assert.True(migrating.NeedsRehash(legacyHash));
        Assert.True(migrating.NeedsRehash(string.Empty));

        var modernHash = migrating.Hash("SuperSecret!42");
        Assert.True(migrating.Verify(modernHash, "SuperSecret!42"));
        Assert.False(migrating.NeedsRehash(modernHash));
    }

    [Fact]
    public async Task Authenticators_Json_Form_Basic_AccessToken_And_Passport_WorkWithPasswordUpgrade()
    {
        var oldHasher = new Pbkdf2PasswordHasher(iterations: 10_000);
        var newHasher = new Pbkdf2PasswordHasher(iterations: 30_000);
        var factory = new PasswordHasherFactory(newHasher);

        var alice = new InMemoryUser("alice", oldHasher.Hash("secret123"), ["ROLE_ADMIN"]);
        var provider = new InMemoryUserProvider([alice]);

        // 1. JSON login + automatic password rehash upgrade
        var jsonAuth = new JsonLoginAuthenticator(provider, factory, passwordUpgrader: provider);
        var jsonReq = Request.Create(
            "/api/login",
            HttpMethods.Post,
            headers: new Dictionary<string, object?> { [HttpHeaders.ContentType] = MediaTypes.ApplicationJsonUtf8 },
            content: "{\"username\":\"alice\",\"password\":\"secret123\"}");

        Assert.True(jsonAuth.Supports(jsonReq));
        var authedJson = await jsonAuth.AuthenticateAsync(jsonReq);
        Assert.Equal("alice", authedJson.UserIdentifier);
        Assert.False(newHasher.NeedsRehash(alice.Password!));
        Assert.IsType<UsernamePasswordToken>(jsonAuth.CreateToken(authedJson, "api"));

        // 2. Form login with CSRF token
        var stack = new RequestStack();
        var csrfManager = new SessionCsrfTokenManager(stack);
        var formReq = Request.Create(
            "/login",
            HttpMethods.Post,
            headers: new Dictionary<string, object?> { [HttpHeaders.ContentType] = MediaTypes.ApplicationFormUrlEncoded });
        formReq.Session = new InMemorySession();
        stack.Push(formReq);

        var csrfToken = csrfManager.GetToken("authenticate");
        formReq.Post.Set("_username", "alice");
        formReq.Post.Set("_password", "secret123");
        formReq.Post.Set("_csrf_token", csrfToken.Value);

        var formAuth = new FormLoginAuthenticator(provider, factory, csrfTokenManager: csrfManager);
        var authedForm = await formAuth.AuthenticateAsync(formReq);
        Assert.Equal("alice", authedForm.UserIdentifier);
        stack.Pop();

        // 3. HTTP Basic Authenticator + EntryPoint challenge
        var basicAuth = new HttpBasicAuthenticator(provider, factory, realm: "Admin Area");
        var basicToken = Convert.ToBase64String(Encoding.UTF8.GetBytes("alice:secret123"));
        var basicReq = Request.Create(
            "/admin",
            headers: new Dictionary<string, object?> { [HttpHeaders.Authorization] = $"Basic {basicToken}" });

        Assert.True(basicAuth.Supports(basicReq));
        var authedBasic = await basicAuth.AuthenticateAsync(basicReq);
        Assert.Equal("alice", authedBasic.UserIdentifier);

        var challenge = await basicAuth.StartAsync(Request.Create("/admin"));
        Assert.Equal(HttpStatusCodes.Unauthorized, challenge.StatusCode);
        Assert.Contains("Basic realm=\"Admin Area\"", challenge.Headers.Get<string>("WWW-Authenticate"));

        // 4. AccessTokenAuthenticator
        var tokenAuth = new AccessTokenAuthenticator(new StubAccessTokenHandler(), provider);
        var bearerReq = Request.Create(
            "/api/profile",
            headers: new Dictionary<string, object?> { [HttpHeaders.Authorization] = "Bearer valid-token-123" });

        Assert.True(tokenAuth.Supports(bearerReq));
        var authedBearer = await tokenAuth.AuthenticateAsync(bearerReq);
        Assert.Equal("alice", authedBearer.UserIdentifier);

        // 5. Passport-based AbstractAuthenticator + UserChecker
        var locked = false;
        var checker = new InMemoryUserChecker(isLocked: _ => locked);
        var passportAuth = new ApiKeyPassportAuthenticator(provider, checker);
        var apiKeyReq = Request.Create(
            "/api/items",
            headers: new Dictionary<string, object?> { ["X-Api-Key"] = "secret-alice" });

        var authedPassport = await passportAuth.AuthenticateAsync(apiKeyReq);
        Assert.Equal("alice", authedPassport.UserIdentifier);

        locked = true;
        await Assert.ThrowsAsync<LockedException>(() => passportAuth.AuthenticateAsync(apiKeyReq));
    }

    [Fact]
    public void Voters_And_AccessDecisionManager_HandleTokensExpressionsAndUnanimousAbstain()
    {
        var hierarchy = new RoleHierarchy(new Dictionary<string, IReadOnlyList<string>>
        {
            ["ROLE_ADMIN"] = ["ROLE_USER"]
        });

        var voters = new IVoter[]
        {
            new RoleVoter(hierarchy),
            new AuthenticatedVoter(),
            new ExpressionVoter(new ExpressionEvaluator(), hierarchy),
            new PostOwnerVoter()
        };

        var adm = new AccessDecisionManager(voters, AccessDecisionStrategy.Affirmative);
        var context = new SecurityContext(hierarchy, adm);

        var alice = new InMemoryUser("alice", roles: ["ROLE_USER"]);
        var bob = new InMemoryUser("bob", roles: ["ROLE_USER"]);
        var post = new PostDocument("p1", "alice");

        context.User = bob;
        Assert.False(context.IsGranted("POST_EDIT", post));

        context.User = alice;
        Assert.True(context.IsGranted("POST_EDIT", post));
        Assert.True(context.IsGranted("user != null and subject.AuthorId == 'alice'", post));
        Assert.True(context.IsGranted(SecurityKeys.IsAuthenticatedFully));

        // Non-expression attribute containing "USER" must abstain rather than fail expression parsing
        Assert.False(context.IsGranted("VIEW_USER", post));

        // RememberMeToken grants IS_AUTHENTICATED_REMEMBERED but denies IS_AUTHENTICATED_FULLY
        context.Token = new RememberMeToken(alice, "main");
        Assert.True(context.IsGranted(SecurityKeys.IsAuthenticatedRemembered));
        Assert.False(context.IsGranted(SecurityKeys.IsAuthenticatedFully));

        // Unanimous strategy requires every attribute to be granted when allowIfAllAbstainDecisions is false
        var unanimous = new AccessDecisionManager(voters, AccessDecisionStrategy.Unanimous, allowIfAllAbstainDecisions: false);
        Assert.False(unanimous.Decide(alice, ["ROLE_USER", "UNHANDLED_ATTRIBUTE"], post));
        Assert.True(unanimous.Decide(alice, ["ROLE_USER", "POST_EDIT"], post));
    }

    [Fact]
    public void SameOriginCsrfTokenManager_ValidatesFetchMetadataAndOriginHeaders()
    {
        var stack = new RequestStack();
        var csrf = new SameOriginCsrfTokenManager(stack);
        var token = csrf.GetToken("form");

        var sameOriginReq = Request.Create(
            "/submit",
            HttpMethods.Post,
            headers: new Dictionary<string, object?> { ["Sec-Fetch-Site"] = "same-origin" });
        stack.Push(sameOriginReq);
        Assert.True(csrf.IsTokenValid(token));
        stack.Pop();

        var crossSiteReq = Request.Create(
            "/submit",
            HttpMethods.Post,
            headers: new Dictionary<string, object?> { ["Sec-Fetch-Site"] = "cross-site" });
        stack.Push(crossSiteReq);
        Assert.False(csrf.IsTokenValid(token));
        stack.Pop();
    }

    [Fact]
    public async Task FirewallListener_MigratesSession_RefreshesUser_HandlesLogoutAndExceptions_AndDispatchesEvents()
    {
        var context = new SecurityContext();
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        var events = new List<string>();
        dispatcher.AddListener<LoginSuccessEvent>(_ => events.Add("login_success"));
        dispatcher.AddListener<LogoutEvent>(_ => events.Add("logout"));

        var alice = new InMemoryUser("alice", roles: ["ROLE_ADMIN"]);
        var provider = new InMemoryUserProvider([alice]);
        var basicEntryPoint = new HttpBasicAuthenticator(provider, new PasswordHasherFactory());

        var firewall = new FirewallListener(
            [new HeaderTokenAuthenticator(), new SessionAuthenticator(provider)],
            context,
            [new FirewallConfig("main", new System.Text.RegularExpressions.Regex("^/"), SecurityEnabled: true, Stateless: false, LogoutPath: "/logout")],
            [new AccessControlRule("^/admin", ["ROLE_ADMIN"])],
            eventDispatcher: dispatcher,
            entryPoint: basicEntryPoint);

        var session = new InMemorySession();
        session.Start();
        var initialSessionId = session.Id;

        var request = Request.Create("/admin/panel", headers: new Dictionary<string, object?> { ["X-Auth-User"] = "admin" });
        request.Session = session;

        await firewall.OnKernelRequestAsync(new RequestEvent(request));

        Assert.NotNull(context.CurrentUser);
        Assert.Equal("admin", context.CurrentUser!.UserIdentifier);
        Assert.NotEqual(initialSessionId, session.Id);
        Assert.Contains("login_success", events);

        // Unauthenticated exception handled by IAuthenticationEntryPoint -> 401
        var unauthReq = Request.Create("/admin/panel");
        context.Reset();
        var exEvent = new ExceptionEvent(unauthReq, new AuthenticationException());
        await firewall.OnKernelExceptionAsync(exEvent);
        Assert.NotNull(exEvent.Response);
        Assert.Equal(HttpStatusCodes.Unauthorized, exEvent.Response!.StatusCode);

        // Logout clears session & dispatches LogoutEvent
        context.User = alice;
        var logoutReq = Request.Create("/logout");
        logoutReq.Session = session;
        var logoutReqEvent = new RequestEvent(logoutReq);
        await firewall.OnKernelRequestAsync(logoutReqEvent);

        Assert.Null(context.CurrentUser);
        Assert.False(session.Has(SecurityKeys.SessionUser));
        Assert.Contains("logout", events);
        Assert.IsType<RedirectResponse>(logoutReqEvent.Response);
    }

    [Fact]
    public void FirewallListener_EnforcesIsGrantedAndCsrf_AndResolvesCurrentUser()
    {
        var adm = new AccessDecisionManager([new RoleVoter(), new PostOwnerVoter()]);
        var context = new SecurityContext(decisionManager: adm);
        var stack = new RequestStack();
        var csrf = new SessionCsrfTokenManager(stack);
        var firewall = new FirewallListener([], context, csrfTokenManager: csrf);

        var adminController = new AdminController();
        var dashboardMethod = typeof(AdminController).GetMethod(nameof(AdminController.Dashboard))!;
        var request = Request.Create("/dashboard");

        Assert.Throws<AuthenticationException>(() => firewall.OnKernelController(new ControllerEvent(request, adminController, dashboardMethod)));

        context.CurrentUser = new TestUser("bob", ["ROLE_USER"]);
        Assert.Throws<AccessDeniedException>(() => firewall.OnKernelController(new ControllerEvent(request, adminController, dashboardMethod)));

        var admin = new TestUser("ada", ["ROLE_ADMIN"]);
        context.CurrentUser = admin;
        request.Attributes.Set(FirewallListener.UserAttributeKey, admin);
        firewall.OnKernelController(new ControllerEvent(request, adminController, dashboardMethod));

        var resolver = new CurrentUserValueResolver();
        var requiredParam = dashboardMethod.GetParameters()[0];
        Assert.True(resolver.Supports(request, requiredParam));
        Assert.Same(admin, resolver.Resolve(request, requiredParam));

        // Mismatched concrete user type throws AccessDeniedException on non-nullable parameter
        var typedParam = typeof(AdminController).GetMethod(nameof(AdminController.TypedUser))!.GetParameters()[0];
        Assert.Throws<AccessDeniedException>(() => resolver.Resolve(request, typedParam));

        // Nullable [CurrentUser] returns null when unauthenticated
        var unauthRequest = Request.Create("/public");
        var optionalParam = typeof(AdminController).GetMethod(nameof(AdminController.OptionalUser))!.GetParameters()[0];
        Assert.Null(resolver.Resolve(unauthRequest, optionalParam));

        // Controller with [IsGranted(SubjectParameterName = "post")] and [ValidateCsrfToken]
        var post = new PostDocument("p1", "ada");
        var editReq = Request.Create("/posts/p1/edit", HttpMethods.Post);
        editReq.Session = new InMemorySession();
        editReq.Attributes.Set("post", post);
        stack.Push(editReq);

        var protectedController = new ProtectedController();
        var editMethod = typeof(ProtectedController).GetMethod(nameof(ProtectedController.Edit))!;

        Assert.Throws<InvalidCsrfTokenException>(() => firewall.OnKernelController(new ControllerEvent(editReq, protectedController, editMethod)));

        var token = csrf.GetToken("edit_post");
        editReq.Post.Set("_token", token.Value);
        firewall.OnKernelController(new ControllerEvent(editReq, protectedController, editMethod));
        stack.Pop();

        var configEx = new SecurityConfigurationException("Invalid firewall");
        Assert.IsAssignableFrom<ISecurityException>(configEx);
    }
}
