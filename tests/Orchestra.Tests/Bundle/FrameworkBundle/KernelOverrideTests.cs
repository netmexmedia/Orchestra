using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Contracts.HttpKernel;
using Orchestra.Tests.Fixtures;

namespace Orchestra.Tests.FrameworkBundle;

public class KernelOverrideTests
{
    [Fact]
    public async Task ServicesYaml_CanReplaceCoreHttpKernel_ViaInterface()
    {
        var tempConfig = Path.Combine(Path.GetTempPath(), $"orchestra_kernel_override_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempConfig);

        try
        {
            var yaml = $"""
                        services:
                          {typeof(IHttpKernel).FullName}:
                            class: {typeof(CustomHttpKernel).FullName}
                        """;
            File.WriteAllText(Path.Combine(tempConfig, "services.yaml"), yaml);

            var kernel = new OrchestraKernel()
                .SetConfigDirectory(tempConfig)
                .Boot(debug: true);

            var browser = new KernelBrowser(kernel);
            var response = await browser.RequestAsync("GET", "/anything");

            Assert.Equal(202, response.StatusCode);
            Assert.Equal("Handled by CustomHttpKernel!", response.Content);
        }
        finally
        {
            Directory.Delete(tempConfig, recursive: true);
        }
    }
}