using Orchestra.Bundle.FluidBundle.DependencyInjection;
using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Contracts.Service;
using Orchestra.Tests.Fixtures;

namespace Orchestra.Tests.Bundle.FluidBundle;

public sealed class FluidBundleTests
{
    [AsController]
    [Route("/fluid-test")]
    public sealed class FluidDemoController : AbstractController
    {
        [Route("/hello", methods: ["GET"])]
        public Task<Response> Hello()
            => RenderAsync("greeting.liquid", new { Name = "Orchestra" });
    }

    [Fact]
    public async Task FluidBundle_LoadsDefaultPathFromYaml_And_RendersTemplate()
    {
        var tempProject = Path.Combine(Path.GetTempPath(), $"orchestra_fluid_{Guid.NewGuid():N}");
        var configDir = Path.Combine(tempProject, "config");
        var viewsDir = Path.Combine(tempProject, "custom_templates");
        Directory.CreateDirectory(Path.Combine(configDir, "packages"));
        Directory.CreateDirectory(viewsDir);

        try
        {
            File.WriteAllText(Path.Combine(viewsDir, "greeting.liquid"), "<h1>Hello {{ Name }}!</h1>");

            File.WriteAllText(Path.Combine(configDir, "bundles.yaml"), """
                bundles:
                  Orchestra.Bundle.FrameworkBundle.FrameworkBundle: [all]
                  Orchestra.Bundle.FluidBundle.FluidBundle: [all]
                """);

            File.WriteAllText(Path.Combine(configDir, "packages", "fluid.yaml"), """
                fluid:
                  default_path: custom_templates
                """);

            var kernel = new OrchestraKernel()
                .SetProjectDirectory(tempProject)
                .ConfigureServices(c => c.Register<FluidDemoController>());

            var httpKernel = kernel.Boot(debug: true);

            var options = kernel.Container.Get<FluidOptions>();
            Assert.Equal(viewsDir, options.TemplatesPath);

            var browser = new KernelBrowser(httpKernel);
            var response = await browser.RequestAsync("GET", "/fluid-test/hello");

            Assert.Equal(200, response.StatusCode);
            Assert.Contains("<h1>Hello Orchestra!</h1>", response.Content);
        }
        finally
        {
            Directory.Delete(tempProject, recursive: true);
        }
    }
}
