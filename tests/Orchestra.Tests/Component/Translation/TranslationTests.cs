using Orchestra.Component.Translation;
using Orchestra.Component.Translation.Exception;
using Xunit;

namespace Orchestra.Tests.Component.Translation;

public class TranslationTests : IDisposable
{
    private readonly string _tempDir;

    public TranslationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_tr_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void Trans_TranslatesFlatAndNestedKeys_WithParameters()
    {
        File.WriteAllText(Path.Combine(_tempDir, "messages.en.json"), """
            {
              "hello": "Hello %name%!",
              "user": {
                "profile": {
                  "title": "Profile for %user%"
                }
              }
            }
            """);

        var translator = new JsonFileTranslator(_tempDir, "en");

        Assert.Equal("Hello Ada!", translator.Trans("hello", new Dictionary<string, object?> { ["name"] = "Ada" }));
        Assert.Equal("Profile for Grace", translator.Trans("user.profile.title", new Dictionary<string, object?> { ["%user%"] = "Grace" }));
        Assert.Equal("untranslated.key", translator.Trans("untranslated.key"));
    }

    [Fact]
    public void Trans_FallsBackFromRegionalToBaseLocale_ThenDefaultLocale_And_SupportsDomains()
    {
        File.WriteAllText(Path.Combine(_tempDir, "messages.nl.json"), """
            {
              "greeting": "Hallo!"
            }
            """);
        File.WriteAllText(Path.Combine(_tempDir, "messages.en.json"), """
            {
              "greeting": "Hello!",
              "fallback_only": "English fallback"
            }
            """);
        File.WriteAllText(Path.Combine(_tempDir, "validators.nl.json"), """
            {
              "required": "Dit veld is verplicht."
            }
            """);

        var translator = new JsonFileTranslator(_tempDir, "en") { Locale = "nl_NL" };

        Assert.Equal("Hallo!", translator.Trans("greeting"));
        Assert.Equal("English fallback", translator.Trans("fallback_only"));
        Assert.Equal("Dit veld is verplicht.", translator.Trans("required", domain: "validators"));
    }

    [Fact]
    public void Trans_MalformedJsonCatalog_ThrowsInvalidResourceException()
    {
        File.WriteAllText(Path.Combine(_tempDir, "messages.en.json"), "{ invalid-json");

        var translator = new JsonFileTranslator(_tempDir, "en");
        var ex = Assert.Throws<InvalidResourceException>(() => translator.Trans("hello"));
        Assert.IsAssignableFrom<ITranslationException>(ex);
    }
}
