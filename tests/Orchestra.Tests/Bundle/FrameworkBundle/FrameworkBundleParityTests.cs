using Microsoft.AspNetCore.Http;
using Orchestra.Bridge.Kestrel;
using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Component.Config.Exception;
using Orchestra.Component.Console;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.Routing.Attribute;
using Xunit;
using HttpMethods = Orchestra.Component.HttpFoundation.HttpMethods;

namespace Orchestra.Tests.Bundle.FrameworkBundle;

public class FrameworkBundleParityTests
{
    [Route("/parity")]
    public sealed class ParityController : AbstractController
    {
        [Route("/search", name: "parity_search", methods: ["GET"])]
        public Response Search([MapQueryParameter] string term, [MapQueryParameter] int page = 1)
            => Json(new { term, page });

        [Route("/fragment", name: "parity_fragment", methods: ["GET"])]
        public Response Fragment(Request request)
            => new($"fragment:{request.Attributes.Get<string>("label")}");

        [Route("/composite", name: "parity_composite", methods: ["GET"])]
        public async Task<Response> Composite()
        {
            var sub = await ForwardAsync(
                typeof(ParityController),
                nameof(Fragment),
                new Dictionary<string, object?> { ["label"] = "header" });

            return new Response($"page[{sub.Content}]");
        }
    }

    [Fact]
    public async Task OrchestraKernel_BootsWithSchemaValidation_Cors_QueryParams_AndSubRequests()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_fw_{Guid.NewGuid():N}");
        var packagesDir = Path.Combine(tempDir, "config", "packages");
        Directory.CreateDirectory(packagesDir);

        await File.WriteAllTextAsync(Path.Combine(packagesDir, "framework.yaml"), """
            framework:
              default_locale: nl
              cors:
                enabled: true
                allowed_origins:
                  - "https://example.com"
            """);

        try
        {
            var kernel = new OrchestraKernel()
                .SetProjectDirectory(tempDir)
                .ConfigureServices(c => c.Register<ParityController>());

            var httpKernel = kernel.Boot(debug: true);

            // 1. [MapQueryParameter] + CORS header
            var searchReq = Request.Create(
                "/parity/search",
                HttpMethods.Get,
                query: new Dictionary<string, object?> { ["term"] = "orchestra", ["page"] = "2" },
                headers: new Dictionary<string, object?> { [HttpHeaders.Origin] = "https://example.com" });

            var searchRes = await httpKernel.HandleAsync(searchReq);
            Assert.Equal(HttpStatusCodes.Ok, searchRes.StatusCode);
            Assert.Contains("\"term\":\"orchestra\"", searchRes.Content);
            Assert.Contains("\"page\":2", searchRes.Content);
            Assert.Equal("https://example.com", searchRes.Headers.Get<string>(HttpHeaders.AccessControlAllowOrigin));

            // 2. AbstractController.ForwardAsync sub-request
            var compositeRes = await httpKernel.HandleAsync(Request.Create("/parity/composite"));
            Assert.Equal("page[fragment:header]", compositeRes.Content);

            // 3. debug:container --tags and debug:router filter via ConsoleApplication
            var console = kernel.Container.Get<ConsoleApplication>();
            using var tagOut = new StringWriter();
            using var tagErr = new StringWriter();
            var originalOut = Console.Out;
            var originalErr = Console.Error;
            try
            {
                Console.SetOut(tagOut);
                Console.SetError(tagErr);
                var tagExit = await console.RunAsync(["debug:container", "kernel.event_subscriber", "--tags"]);
                Assert.True(tagExit == 0, $"Expected 0, got {tagExit}. Error: {tagErr}");
                Assert.Contains("CorsListener", tagOut.ToString());

                using var routeOut = new StringWriter();
                Console.SetOut(routeOut);
                var routeExit = await console.RunAsync(["debug:router", "parity_search"]);
                Assert.True(routeExit == 0, $"Expected 0, got {routeExit}. Error: {tagErr}");
                Assert.Contains("/parity/search", routeOut.ToString());
            }
            finally
            {
                Console.SetOut(originalOut);
                Console.SetError(originalErr);
            }

        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task OrchestraKernel_RejectsInvalidFrameworkConfigSchema()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_fw_bad_{Guid.NewGuid():N}");
        var packagesDir = Path.Combine(tempDir, "config", "packages");
        Directory.CreateDirectory(packagesDir);

        await File.WriteAllTextAsync(Path.Combine(packagesDir, "framework.yaml"), """
            framework:
              cors:
                max_age: -50
            """);

        try
        {
            var kernel = new OrchestraKernel().SetProjectDirectory(tempDir);
            var ex = Assert.Throws<InvalidConfigurationException>(() => kernel.Boot());
            Assert.Equal("framework.cors.max_age", ex.Path);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task KestrelBridge_WritesCookies_BinaryFiles_AndStreamedResponses()
    {
        var httpContext = new DefaultHttpContext();
        var bodyStream = new MemoryStream();
        httpContext.Response.Body = bodyStream;

        var streamed = new StreamedResponse(async (stream, ct) =>
        {
            await stream.WriteAsync("streamed-ok"u8.ToArray(), ct);
        });
        streamed.SetCookie(Cookie.Create("c1", "v1"));
        streamed.SetCookie(Cookie.Create("c2", "v2"));

        await KestrelHttpFoundationBridge.WriteOrchestraResponseAsync(httpContext, streamed);

        Assert.Equal(2, httpContext.Response.Headers.SetCookie.Count);
        bodyStream.Position = 0;
        using var reader = new StreamReader(bodyStream);
        Assert.Equal("streamed-ok", await reader.ReadToEndAsync());
    }
}
