using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Security.Authentication;
using Orchestra.Contracts.ExpressionLanguage;
using Orchestra.Contracts.Security;
using Orchestra.Tests.Fixtures;

namespace Orchestra.Tests.Bundle.SecurityBundle;

public sealed class SecurityBundleTests
{
    private sealed record DemoUser(string UserIdentifier, IReadOnlyList<string> Roles) : IUser;

    private sealed class ApiKeyAuthenticator : IAuthenticator
    {
        public bool Supports(Request request) => request.Headers.Has("X-Api-Key");

        public Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
        {
            var roles = request.Headers.Get<string>("X-Api-Key") == "super-key"
                ? new[] { "ROLE_SUPER_ADMIN" }
                : new[] { "ROLE_USER" };

            return Task.FromResult<IUser>(new DemoUser("api@orchestra.dev", roles));
        }
    }

    [Fact]
    public async Task SecurityBundle_EvaluatesRoleHierarchy_And_IsGrantedExpression()
    {
        var tempConfig = Path.Combine(Path.GetTempPath(), $"orchestra_sec_suite_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(tempConfig, "packages"));

        try
        {
            File.WriteAllText(Path.Combine(tempConfig, "bundles.yaml"), """
                bundles:
                  Orchestra.Bundle.FrameworkBundle.FrameworkBundle: [all]
                  Orchestra.Bundle.SecurityBundle.SecurityBundle: [all]
                """);

            File.WriteAllText(Path.Combine(tempConfig, "packages", "security.yaml"), """
                security:
                  role_hierarchy:
                    ROLE_SUPER_ADMIN: [ROLE_ADMIN]
                    ROLE_ADMIN: [ROLE_USER]
                  access_control:
                    - { path: ^/secure, roles: ROLE_ADMIN }
                """);

            File.WriteAllText(Path.Combine(tempConfig, "routes.yaml"), $"""
                                                                        secure_route:
                                                                          path: /secure
                                                                          controller: {typeof(YamlRouteDemoController).FullName}::Hello
                                                                          methods: [GET]
                                                                        """);


            var kernel = new OrchestraKernel()
                .SetConfigDirectory(tempConfig)
                .ConfigureServices(c =>
                {
                    c.Register<YamlRouteDemoController>();
                    c.Register<ApiKeyAuthenticator>();
                });

            var httpKernel = kernel.Boot(debug: true);
            var browser = new KernelBrowser(httpKernel);

            var denied = await browser.RequestAsync("GET", "/secure", headers: new Dictionary<string, string>
            {
                ["X-Api-Key"] = "basic-key"
            });
            Assert.Equal(403, denied.StatusCode);

            var allowed = await browser.RequestAsync("GET", "/secure", headers: new Dictionary<string, string>
            {
                ["X-Api-Key"] = "super-key"
            });
            Assert.Equal(200, allowed.StatusCode);

            var expr = kernel.Container.Get<IExpressionLanguage>();
            Assert.True(expr.EvaluateBool("is_granted('ROLE_USER')"));
            Assert.True(expr.EvaluateBool("is_granted('ROLE_ADMIN')"));
        }
        finally
        {
            Directory.Delete(tempConfig, recursive: true);
        }
    }
}
