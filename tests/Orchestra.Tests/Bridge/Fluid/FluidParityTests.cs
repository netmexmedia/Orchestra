using Orchestra.Bridge.Fluid;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpFoundation.Session;
using Orchestra.Component.Routing;
using Orchestra.Component.Routing.Generator;
using Orchestra.Component.Security.Core;
using Orchestra.Component.Security.Csrf;
using Orchestra.Component.Security.User;
using RequestStack = Orchestra.Component.HttpKernel.RequestStack;
using Xunit;

namespace Orchestra.Tests.Bridge.Fluid;

public class FluidParityTests
{
    [Fact]
    public async Task FluidRenderer_SupportsPath_CsrfToken_IsGranted_AndAppGlobals()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_fluid_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            await File.WriteAllTextAsync(Path.Combine(tempDir, "dashboard.liquid"), """
                <p>User: {{ app.user.UserIdentifier }} ({{ app.environment }})</p>
                <p>URL: {{ 'article_show' | path: id: 7 }}</p>
                <input type="hidden" name="_token" value="{{ 'delete_post' | csrf_token }}" />
                {% assign can_admin = 'ROLE_ADMIN' | is_granted %}
                {% if can_admin %}<span>AdminPanel</span>{% endif %}
                {% for msg in app.flashes.success %}<div>{{ msg }}</div>{% endfor %}
                """);

            var routes = new RouteCollection();
            routes.Add(new Route("article_show", "/articles/{id}"));
            var urlGenerator = new UrlGenerator(routes);

            var requestStack = new RequestStack();
            var session = new InMemorySession();
            session.AddFlash("success", "Saved!");
            var request = Request.Create("/dashboard");
            request.Session = session;
            requestStack.Push(request);

            var csrfManager = new SessionCsrfTokenManager(requestStack);
            var securityContext = new SecurityContext();
            securityContext.User = new InMemoryUser("alice", roles: ["ROLE_ADMIN"]);

            var renderer = new FluidRenderer(
                tempDir,
                urlGenerator: urlGenerator,
                csrfTokenManager: csrfManager,
                securityContext: securityContext,
                requestStack: requestStack,
                environment: "prod");

            var html = await renderer.RenderAsync("dashboard.liquid");

            Assert.Contains("User: alice (prod)", html);
            Assert.Contains("URL: /articles/7", html);
            Assert.Contains($"value=\"{csrfManager.GetToken("delete_post").Value}\"", html);
            Assert.Contains("<span>AdminPanel</span>", html);
            Assert.Contains("<div>Saved!</div>", html);

            requestStack.Pop();
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
