using System.Globalization;
using Orchestra.Component.Translation;
using Orchestra.Component.Translation.Dumper;
using Orchestra.Component.Translation.Exception;
using Orchestra.Component.Translation.Formatter;
using Orchestra.Component.Translation.Loader;
using Orchestra.Contracts.Translation;
using Xunit;
using InvalidArgumentException = Orchestra.Component.Translation.Exception.InvalidArgumentException;
using LogicException = Orchestra.Component.Translation.Exception.LogicException;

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
    public void Trans_TranslatesFlatAndNestedKeys_WithAtomicSinglePassParameters()
    {
        File.WriteAllText(Path.Combine(_tempDir, "messages.en.json"), """
            {
              "hello": "Hello %name%!",
              "swap": "%a% and %b%",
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

        // Verify atomic single-pass replacement prevents cascading substitution
        var swapped = translator.Trans("swap", new Dictionary<string, object?>
        {
            ["a"] = "%b%",
            ["b"] = "resolved"
        });
        Assert.Equal("%b% and resolved", swapped);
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
    public void Trans_MalformedOrNonObjectJsonCatalog_ThrowsInvalidResourceException()
    {
        var malformedPath = Path.Combine(_tempDir, "messages.en.json");
        File.WriteAllText(malformedPath, "{ invalid-json");

        var translator = new JsonFileTranslator(_tempDir, "en");
        var ex = Assert.Throws<InvalidResourceException>(() => translator.Trans("hello"));
        Assert.IsAssignableFrom<ITranslationException>(ex);

        File.WriteAllText(malformedPath, "[\"not-an-object\"]");
        Assert.Throws<InvalidResourceException>(() => translator.Trans("hello"));
    }

    [Fact]
    public void Translator_BlocksInvalidOrTraversalLocalesAndDomains()
    {
        var translator = new Translator("en");
        Assert.Throws<InvalidArgumentException>(() => translator.Locale = "../etc/passwd");
        Assert.Throws<InvalidArgumentException>(() => translator.Trans("hello", locale: "../../secret"));

        var jsonTranslator = new JsonFileTranslator(_tempDir, "en");
        Assert.Throws<InvalidArgumentException>(() => jsonTranslator.Trans("hello", domain: "../evil"));
    }

    [Fact]
    public void MessageCatalogue_SupportsFallbackChainAndCircularReferenceDetection()
    {
        var en = new MessageCatalogue("en", new Dictionary<string, IDictionary<string, string>>
        {
            ["messages"] = new Dictionary<string, string> { ["only_en"] = "English", ["shared"] = "EN" }
        });
        var nl = new MessageCatalogue("nl", new Dictionary<string, IDictionary<string, string>>
        {
            ["messages"] = new Dictionary<string, string> { ["shared"] = "NL" }
        });
        var nlNl = new MessageCatalogue("nl_NL");

        nl.AddFallbackCatalogue(en);
        nlNl.AddFallbackCatalogue(nl);

        Assert.Equal("NL", nlNl.Get("shared"));
        Assert.Equal("English", nlNl.Get("only_en"));
        Assert.True(nlNl.Has("only_en"));
        Assert.False(nlNl.Defines("only_en"));

        Assert.Throws<LogicException>(() => en.AddFallbackCatalogue(nlNl));
    }

    [Fact]
    public void MessageFormatter_SupportsSymfonyIntervals_CldrPluralRules_AndIcuFormat()
    {
        var formatter = new MessageFormatter();

        var apples = "{0} No apples|{1} One apple|]1,Inf[ %count% apples";
        Assert.Equal("No apples", formatter.Format(apples, "en", new Dictionary<string, object?> { ["count"] = 0 }));
        Assert.Equal("One apple", formatter.Format(apples, "en", new Dictionary<string, object?> { ["count"] = 1 }));
        Assert.Equal("5 apples", formatter.Format(apples, "en", new Dictionary<string, object?> { ["count"] = 5 }));

        // Russian CLDR 3-form pluralization (one, few, many)
        var ruForms = "%count% файл|%count% файла|%count% файлов";
        Assert.Equal("1 файл", formatter.Format(ruForms, "ru", new Dictionary<string, object?> { ["count"] = 1 }));
        Assert.Equal("3 файла", formatter.Format(ruForms, "ru", new Dictionary<string, object?> { ["count"] = 3 }));
        Assert.Equal("5 файлов", formatter.Format(ruForms, "ru", new Dictionary<string, object?> { ["count"] = 5 }));

        // ICU plural & select
        var icu = "{gender, select, female {{count, plural, =0 {She has no items.} one {She has # item.} other {She has # items.}}} other {They have # items.}}";
        Assert.Equal("She has no items.", formatter.Format(icu, "en", new Dictionary<string, object?> { ["gender"] = "female", ["count"] = 0 }));
        Assert.Equal("She has 4 items.", formatter.Format(icu, "en", new Dictionary<string, object?> { ["gender"] = "female", ["count"] = 4 }));
    }

    [Fact]
    public void LoadersAndDumpers_RoundTrip_JsonCsvPoAndXliff()
    {
        var catalogue = new MessageCatalogue("fr", new Dictionary<string, IDictionary<string, string>>
        {
            ["messages"] = new Dictionary<string, string>
            {
                ["welcome"] = "Bienvenue %name%!",
                ["goodbye"] = "Au revoir"
            }
        });

        var dumpOptions = new Dictionary<string, object?> { ["path"] = _tempDir };

        // JSON
        new JsonFileDumper().Dump(catalogue, dumpOptions);
        var fromJson = new JsonFileLoader().Load(Path.Combine(_tempDir, "messages.fr.json"), "fr");
        Assert.Equal("Bienvenue %name%!", fromJson.Get("welcome"));

        // CSV
        new CsvFileDumper().Dump(catalogue, dumpOptions);
        var fromCsv = new CsvFileLoader().Load(Path.Combine(_tempDir, "messages.fr.csv"), "fr");
        Assert.Equal("Au revoir", fromCsv.Get("goodbye"));

        // PO
        new PoFileDumper().Dump(catalogue, dumpOptions);
        var fromPo = new PoFileLoader().Load(Path.Combine(_tempDir, "messages.fr.po"), "fr");
        Assert.Equal("Bienvenue %name%!", fromPo.Get("welcome"));

        // XLIFF 1.2 (plus XXE DTD rejection check)
        new XliffFileDumper().Dump(catalogue, dumpOptions);
        var fromXlf = new XliffFileLoader().Load(Path.Combine(_tempDir, "messages.fr.xlf"), "fr");
        Assert.Equal("Au revoir", fromXlf.Get("goodbye"));

        var xxePath = Path.Combine(_tempDir, "xxe.xlf");
        File.WriteAllText(xxePath, """<?xml version="1.0"?><!DOCTYPE foo [<!ENTITY xxe SYSTEM "file:///etc/passwd">]><xliff version="1.2"/>""");
        Assert.Throws<InvalidResourceException>(() => new XliffFileLoader().Load(xxePath, "fr"));
    }

    [Fact]
    public void Translator_Decorators_TranslatableMessage_And_LocaleSwitcher_WorkTogether()
    {
        var translator = new Translator("nl_NL");
        translator.AddLoader("array", new ArrayLoader());
        translator.SetFallbackLocales(["en"]);

        translator.AddResource("array", new Dictionary<string, string> { ["hello"] = "Hallo %name%" }, "nl");
        translator.AddResource("array", new Dictionary<string, string> { ["hello"] = "Hello %name%", ["only_en"] = "Only English" }, "en");

        var collector = new DataCollectorTranslator(translator);
        var logging = new LoggingTranslator(collector);

        var msg = TranslatableMessage.T("hello", new Dictionary<string, object?> { ["name"] = "Orchestra" });
        Assert.Equal("Hallo Orchestra", logging.Trans(msg));
        Assert.Equal("Only English", logging.Trans("only_en"));
        Assert.Equal("missing.key", logging.Trans("missing.key"));

        Assert.Equal(2, collector.CountFallbacks);
        Assert.Equal(1, collector.CountMissings);
        Assert.Contains(logging.Logs, l => l.Level == TranslationLogLevel.Warning && l.Id == "missing.key");

        var aware = new IdentityTranslator(locale: "nl_NL");
        var switcher = new LocaleSwitcher(translator, [aware]);
        using (switcher.UseLocale("en"))
        {
            Assert.Equal("en", translator.Locale);
            Assert.Equal("en", aware.Locale);
            Assert.Equal("Hello Orchestra", translator.Trans(msg));
        }

        Assert.Equal("nl_NL", translator.Locale);
        Assert.Equal("nl_NL", aware.Locale);

        collector.Reset();
        Assert.Empty(collector.CollectedMessages);
    }
}
