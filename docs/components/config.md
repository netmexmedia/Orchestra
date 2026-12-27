# Orchestra.Component.Config

Loads, validates, merges, and resolves YAML configuration files, bundle manifests, and service definitions for Orchestra applications.

## Dependencies
- `Orchestra.Contracts.Config`
- `Orchestra.Component.DependencyInjection`
- `YamlDotNet`

## Basic Usage

```csharp
var parser = new YamlDotNetFileParser();
var resolver = new AppDomainTypeResolver();

// 1. Load package configs (config/packages/*.yaml + config/packages/{env}/*.yaml)
var configTree = new PackageConfigLoader(parser).Load("config", "prod");
var secret = configTree.GetSection("framework").GetString("secret");

// 2. Validate & merge configuration against a TreeBuilder schema
var processor = new ConfigurationProcessor();
var validatedTree = processor.ProcessConfiguration(new FrameworkConfiguration(), [rawBaseConfig, rawEnvConfig]);

// 3. Load enabled bundles from config/bundles.yaml
var bundles = new BundlesYamlLoader(parser, resolver).Load<IBundle>("config", "prod");

// 4. Load parameters and service definitions into ContainerBuilder
new YamlServiceLoader(parser, resolver).Load("config", containerBuilder, "prod");
```

## Key Features & Extension Points
* `TreeBuilder` & `ConfigurationProcessor`: Define Symfony-style configuration schemas via `IConfiguration` (`ArrayNode`, `ScalarNode`, `IntegerNode`, `FloatNode`, `BooleanNode`, `EnumNode`, `VariableNode`, `UseAttributeAsKey`, `FixXmlConfig`, `BeforeNormalization`, `Validate`) and merge/validate multiple YAML layers.
* `ConfigurationTree`: Typed accessors (`GetSection`, `GetString`, `GetInt`, `GetBool`, `GetStringList`) with automatic `%env(VAR)%` placeholder expansion.
* `PackageConfigLoader`: Recursively deep-merges base package YAML files with environment-specific overrides.
* `YamlServiceLoader`: Supports service classes, constructor `arguments` (`@ServiceRef` and `%param%`), `lifetime`, `tags`, short/long `@alias` syntax, and embedded bundle resources (`Resources/config/*.yaml`).
* Custom Parsers / Type Resolvers: Implement `IYamlFileParser` or `ITypeResolver` from `Orchestra.Contracts.Config`.

## Exceptions (`IConfigException`)

| Exception                       | When Thrown                                                                                                     |
|---------------------------------|-----------------------------------------------------------------------------------------------------------------|
| `InvalidConfigurationException` | Configuration fails schema validation (missing required option, unrecognized key, type/range/enum mismatch).    |
| `TypeResolutionException`       | A YAML `class` entry references a type name that cannot be resolved.                                            |
| `ServiceConfigurationException` | A service definition is invalid, incompatible with its interface, or references an unknown `@service` argument. |
