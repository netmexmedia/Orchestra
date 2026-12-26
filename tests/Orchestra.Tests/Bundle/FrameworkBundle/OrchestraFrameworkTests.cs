using System.Reflection;
using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.SecurityBundle;
using Orchestra.Tests.Fixtures;

namespace Orchestra.Tests.FrameworkBundle;

public class OrchestraFrameworkTests
{
    private static KernelBrowser CreateClient()
    {
        Environment.SetEnvironmentVariable("TEST_SECRET", "unit_test_secret");

        var kernel = new OrchestraKernel()
            .AddBundle<SecurityBundle>()
            .ConfigureServices(c => c.SetParameter("app.env_label", "testing"))
            .RegisterApplicationAssembly(Assembly.GetExecutingAssembly());

        return new KernelBrowser(kernel.Boot(debug: true));
    }

    [Fact]
    public async Task Route_WithRegexParameter_And_Autowire_Returns200()
    {
        var client = CreateClient();

        var response = await client.RequestAsync("GET", "/test/items/42?filter=active");

        Assert.Equal(200, response.StatusCode);
        Assert.Equal("Orchestra-Test", response.Headers.Get<string>("X-Test-Header"));

        using var json = client.GetJsonResponse();
        Assert.Equal(42, json.RootElement.GetProperty("id").GetInt32());
        Assert.Equal("active", json.RootElement.GetProperty("filter").GetString());
        Assert.Equal("testing:unit_test_secret", json.RootElement.GetProperty("config").GetString());
    }

    [Fact]
    public async Task MapRequestPayload_WithInvalidData_Returns422Violations()
    {
        var client = CreateClient();

        var response = await client.RequestAsync("POST", "/test/items", new
        {
            name = "ab", // Too short (MinLength = 3)
            email = "invalid-email"
        });

        Assert.Equal(422, response.StatusCode);
        using var json = client.GetJsonResponse();
        Assert.Equal(2, json.RootElement.GetProperty("violations").GetArrayLength());
    }

    [Fact]
    public async Task Firewall_EnforcesAuthentication_And_Roles()
    {
        var client = CreateClient();

        // 1. Unauthenticated -> 401
        var unauth = await client.RequestAsync("GET", "/test/admin");
        Assert.Equal(401, unauth.StatusCode);

        // 2. Wrong Role -> 403
        var forbidden = await client.RequestAsync("GET", "/test/admin", headers: new Dictionary<string, string>
        {
            ["X-Auth-Token"] = "user-token"
        });
        Assert.Equal(403, forbidden.StatusCode);

        // 3. Admin Role -> 200
        var allowed = await client.RequestAsync("GET", "/test/admin", headers: new Dictionary<string, string>
        {
            ["X-Auth-Token"] = "admin-token"
        });
        Assert.Equal(200, allowed.StatusCode);
        using var json = client.GetJsonResponse();
        Assert.Equal("admin@test.dev", json.RootElement.GetProperty("user").GetString());
    }

    [Fact]
    public async Task Serializer_FiltersProperties_ByActiveGroups()
    {
        var client = CreateClient();

        // 1. Public endpoint -> only "email" should be serialized
        var pubRes = await client.RequestAsync("GET", "/test/account/public");
        Assert.Equal(200, pubRes.StatusCode);
        using (var pubJson = client.GetJsonResponse())
        {
            Assert.Equal("dev@orchestra.dev", pubJson.RootElement.GetProperty("email").GetString());
            Assert.False(pubJson.RootElement.TryGetProperty("secretNotes", out _));
            Assert.False(pubJson.RootElement.TryGetProperty("internalHash", out _));
        }

        // 2. Admin endpoint -> "email" and "secretNotes" serialized, "internalHash" still hidden
        var adminRes = await client.RequestAsync("GET", "/test/account/admin");
        Assert.Equal(200, adminRes.StatusCode);
        using (var adminJson = client.GetJsonResponse())
        {
            Assert.Equal("dev@orchestra.dev", adminJson.RootElement.GetProperty("email").GetString());
            Assert.Equal("VIP customer", adminJson.RootElement.GetProperty("secretNotes").GetString());
            Assert.False(adminJson.RootElement.TryGetProperty("internalHash", out _));
        }
    }
}
