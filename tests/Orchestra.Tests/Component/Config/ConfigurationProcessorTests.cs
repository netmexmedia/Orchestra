using Orchestra.Component.Config.Definition;
using Orchestra.Component.Config.Exception;
using Orchestra.Contracts.Config;
using Xunit;

namespace Orchestra.Tests.Component.Config;

public class ConfigurationProcessorTests
{
    private sealed class FrameworkSampleConfiguration : IConfiguration
    {
        public ITreeBuilder GetConfigTreeBuilder()
        {
            var treeBuilder = new TreeBuilder("framework");

            treeBuilder.RootNode
                .Children()
                    .ScalarNode("secret").IsRequired().CannotBeEmpty().End()
                    .BooleanNode("debug").DefaultValue(false).End()
                    .IntegerNode("session_lifetime").Min(60).Max(86400).DefaultValue(3600).End()
                    .FloatNode("sample_rate").Min(0.0).Max(1.0).DefaultValue(1.0).End()
                    .EnumNode("cache_pool").Values("memory", "redis", "filesystem").DefaultValue("memory").End()
                    .ArrayNode("trusted_proxies")
                        .ScalarPrototype().EndPrototype()
                    .End()
                    .ArrayNode("clients")
                        .UseAttributeAsKey("name")
                        .ArrayPrototype()
                            .Children()
                                .ScalarNode("base_uri").IsRequired().End()
                                .IntegerNode("timeout").DefaultValue(30).End()
                            .End()
                        .EndPrototype()
                    .End()
                .End();

            return treeBuilder;
        }
    }

    [Fact]
    public void Process_AppliesDefaults_AndMergesMultipleConfigs()
    {
        var processor = new ConfigurationProcessor();
        var config = new FrameworkSampleConfiguration();

        var baseConfig = new Dictionary<string, object?>
        {
            ["framework"] = new Dictionary<string, object?>
            {
                ["secret"] = "s3cr3t",
                ["trusted_proxies"] = new List<object?> { "127.0.0.1" },
                ["clients"] = new List<object?>
                {
                    new Dictionary<string, object?> { ["name"] = "github", ["base_uri"] = "https://github.com" }
                }
            }
        };

        var prodOverride = new Dictionary<string, object?>
        {
            ["framework"] = new Dictionary<string, object?>
            {
                ["debug"] = true,
                ["cache_pool"] = "redis",
                ["trusted_proxies"] = new List<object?> { "10.0.0.1" },
                ["clients"] = new List<object?>
                {
                    new Dictionary<string, object?> { ["name"] = "github", ["timeout"] = 10 },
                    new Dictionary<string, object?> { ["name"] = "stripe", ["base_uri"] = "https://stripe.com" }
                }
            }
        };

        var tree = processor.ProcessConfiguration(config, [baseConfig, prodOverride]);

        Assert.Equal("s3cr3t", tree.GetString("secret"));
        Assert.True(tree.GetBool("debug"));
        Assert.Equal(3600, tree.GetInt("session_lifetime"));
        Assert.Equal("redis", tree.GetString("cache_pool"));
        Assert.Equal(["127.0.0.1", "10.0.0.1"], tree.GetStringList("trusted_proxies"));

        var clients = tree.GetSection("clients");
        Assert.Equal("https://github.com", clients.GetSection("github").GetString("base_uri"));
        Assert.Equal(10, clients.GetSection("github").GetInt("timeout"));
        Assert.Equal("https://stripe.com", clients.GetSection("stripe").GetString("base_uri"));
        Assert.Equal(30, clients.GetSection("stripe").GetInt("timeout"));
    }

    [Fact]
    public void Process_ThrowsInvalidConfigurationException_OnMissingRequiredOrUnknownOption()
    {
        var processor = new ConfigurationProcessor();
        var config = new FrameworkSampleConfiguration();

        var missingRequired = new Dictionary<string, object?>
        {
            ["framework"] = new Dictionary<string, object?>
            {
                ["debug"] = true
            }
        };

        var ex1 = Assert.Throws<InvalidConfigurationException>(() => processor.Process(config, [missingRequired]));
        Assert.Equal("framework.secret", ex1.Path);

        var unknownKey = new Dictionary<string, object?>
        {
            ["framework"] = new Dictionary<string, object?>
            {
                ["secret"] = "ok",
                ["non_existent_option"] = 123
            }
        };

        var ex2 = Assert.Throws<InvalidConfigurationException>(() => processor.Process(config, [unknownKey]));
        Assert.Equal("framework", ex2.Path);
        Assert.Contains("Unrecognized option \"non_existent_option\"", ex2.Message);
    }

    [Fact]
    public void Process_EnforcesNumericRangeAndEnumConstraints()
    {
        var processor = new ConfigurationProcessor();
        var config = new FrameworkSampleConfiguration();

        var outOfRange = new Dictionary<string, object?>
        {
            ["framework"] = new Dictionary<string, object?>
            {
                ["secret"] = "ok",
                ["session_lifetime"] = 5
            }
        };

        var rangeEx = Assert.Throws<InvalidConfigurationException>(() => processor.Process(config, [outOfRange]));
        Assert.Equal("framework.session_lifetime", rangeEx.Path);

        var badEnum = new Dictionary<string, object?>
        {
            ["framework"] = new Dictionary<string, object?>
            {
                ["secret"] = "ok",
                ["cache_pool"] = "memcached"
            }
        };

        var enumEx = Assert.Throws<InvalidConfigurationException>(() => processor.Process(config, [badEnum]));
        Assert.Equal("framework.cache_pool", enumEx.Path);
        Assert.Contains("Permissible values", enumEx.Message);
    }
}
