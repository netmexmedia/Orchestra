using Orchestra.Component.ExpressionLanguage;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpFoundation.Session;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Security.Authentication;
using Orchestra.Component.Security.Authorization;
using Orchestra.Component.Security.Core;
using Orchestra.Component.Security.Csrf;
using Orchestra.Component.Security.Exception;
using Orchestra.Component.Security.Hasher;
using Orchestra.Component.Security.User;
using Orchestra.Contracts.Security;
using RequestStack = Orchestra.Component.HttpKernel.RequestStack;
using Xunit;

namespace Orchestra.Tests.Component.Security;

public class SecurityParityTests
{
    public sealed record PostDocument(string Id, string AuthorId);

    public sealed class PostOwnerVoter : Voter<PostDocument>
    {
        protected override bool Supports(string attribute, object? subject)
            => attribute == "POST_EDIT" && subject is PostDocument;

        protected override bool VoteOnAttribute(string attribute, PostDocument subject, IUser? user)
            => user is not null && user.UserIdentifier == subject.AuthorId;
    }

    public sealed class ProtectedController
    {
        [IsGranted("POST_EDIT", SubjectParameterName = "post")]
        [ValidateCsrfToken("edit_post")]
        public Response Edit() => new("edited");
    }

    private sealed class StubAccessTokenHandler : IAccessTokenHandler
    {
        public Task<string> GetUserIdentifierFromAsync(string accessToken, CancellationToken cancellationToken = default)
            => accessToken == "valid-token-123"
                ? Task.FromResult("alice")
                : throw new AuthenticationException("Invalid bearer token.");
    }

    [Fact]
    public void PasswordHasher_HashesVerifiesAndDetectsRehash()
    {
        var legacyHasher = new Pbkdf2PasswordHasher(iterations: 10_000);
        var strongHasher = new Pbkdf2PasswordHasher(iterations: 50_000);

        var hash = legacyHasher.Hash("SuperSecret!42");
        Assert.True(legacyHasher.Verify(hash, "SuperSecret!42"));
        Assert.False(legacyHasher.Verify(hash, "WrongPassword"));
        Assert.True(strongHasher.NeedsRehash(hash));
        Assert.False(strongHasher.NeedsRehash(strongHasher.Hash("SuperSecret!42")));
    }

    [Fact]
    public async Task Authenticators_JsonLogin_FormLogin_AndAccessToken_WorkWithPasswordUpgrade()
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

        // 3. AccessTokenAuthenticator
        var tokenAuth = new AccessTokenAuthenticator(new StubAccessTokenHandler(), provider);
        var bearerReq = Request.Create(
            "/api/profile",
            headers: new Dictionary<string, object?> { [HttpHeaders.Authorization] = "Bearer valid-token-123" });

        Assert.True(tokenAuth.Supports(bearerReq));
        var authedBearer = await tokenAuth.AuthenticateAsync(bearerReq);
        Assert.Equal("alice", authedBearer.UserIdentifier);
    }

    [Fact]
    public void Voters_AccessDecisionManager_AndFirewallListener_EnforceSubjectGrantsAndCsrf()
    {
        var hierarchy = new RoleHierarchy(new Dictionary<string, IReadOnlyList<string>>
        {
            ["ROLE_ADMIN"] = ["ROLE_USER"]
        });

        var voters = new IVoter[]
        {
            new RoleVoter(hierarchy),
            new ExpressionVoter(new ExpressionEvaluator(), hierarchy),
            new PostOwnerVoter()
        };

        var adm = new AccessDecisionManager(voters, AccessDecisionStrategy.Affirmative);
        var context = new SecurityContext(hierarchy, adm);
        var stack = new RequestStack();
        var csrf = new SessionCsrfTokenManager(stack);
        var firewall = new FirewallListener([], context, csrfTokenManager: csrf);

        var alice = new InMemoryUser("alice", roles: ["ROLE_USER"]);
        var bob = new InMemoryUser("bob", roles: ["ROLE_USER"]);
        var post = new PostDocument("p1", "alice");

        context.User = bob;
        Assert.False(context.IsGranted("POST_EDIT", post));

        context.User = alice;
        Assert.True(context.IsGranted("POST_EDIT", post));
        Assert.True(context.IsGranted("user != null and subject.AuthorId == 'alice'", post));

        // Controller check with [IsGranted(SubjectParameterName = "post")] and [ValidateCsrfToken("edit_post")]
        var req = Request.Create("/posts/p1/edit", HttpMethods.Post);
        req.Session = new InMemorySession();
        req.Attributes.Set("post", post);
        stack.Push(req);

        var controller = new ProtectedController();
        var method = typeof(ProtectedController).GetMethod(nameof(ProtectedController.Edit))!;

        // Missing CSRF token -> InvalidCsrfTokenException
        Assert.Throws<InvalidCsrfTokenException>(() => firewall.OnKernelController(new ControllerEvent(req, controller, method)));

        // Valid CSRF token -> succeeds
        var token = csrf.GetToken("edit_post");
        req.Post.Set("_token", token.Value);
        firewall.OnKernelController(new ControllerEvent(req, controller, method));
        stack.Pop();
    }
}
