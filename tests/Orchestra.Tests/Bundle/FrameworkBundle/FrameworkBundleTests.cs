using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Contracts.Translation;
using Orchestra.Tests.Fixtures;

namespace Orchestra.Tests.Bundle.FrameworkBundle;

public sealed class FrameworkBundleTests
{
    [Fact]
    public async Task FrameworkBundle_SwitchesLocale_ViaQueryParameterAndSession()
    {
        var tempProject = Path.Combine(Path.GetTempPath(), $"orchestra_fw_{Guid.NewGuid():N}");
        var configDir = Path.Combine(tempProject, "config");
        var translationsDir = Path.Combine(tempProject, "translations");
        Directory.CreateDirectory(Path.Combine(configDir, "packages"));
        Directory.CreateDirectory(translationsDir);

        try
        {
            File.WriteAllText(Path.Combine(translationsDir, "messages.en.json"), """{"welcome": "Welcome"}""");
            File.WriteAllText(Path.Combine(translationsDir, "messages.nl.json"), """{"welcome": "Welkom"}""");

            File.WriteAllText(Path.Combine(configDir, "packages", "framework.yaml"), """
                framework:
                  default_locale: en
                  translations_path: translations
                """);

            var kernel = new OrchestraKernel()
                .SetProjectDirectory(tempProject);

            var browser = new KernelBrowser(kernel.Boot(debug: true));
            var translator = kernel.Container.Get<ITranslator>();

            Assert.Equal("en", kernel.Container.GetParameter(FrameworkParameters.DefaultLocale));
            Assert.Equal("Welcome", translator.Trans("welcome"));

            await browser.RequestAsync("GET", "/_nonexistent?locale=nl");
            Assert.Equal("nl", translator.Locale);
            Assert.Equal("Welkom", translator.Trans("welcome"));
        }
        finally
        {
            Directory.Delete(tempProject, recursive: true);
        }
    }
}