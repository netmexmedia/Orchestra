# Orchestra.Component.Translation

Loads JSON translation catalogs by domain and locale, interpolates `%param%` placeholders, and resolves regional and default locale fallbacks.

## Dependencies
- `Orchestra.Contracts.Translation`

## Basic Usage

```csharp
var translator = new JsonFileTranslator("translations", defaultLocale: "en")
{
    Locale = "nl_NL"
};

var greeting = translator.Trans("user.welcome", new Dictionary<string, object?> { ["name"] = "Ada" });
```

## Key Features & Extension Points
* Catalog Naming: Reads `{domain}.{locale}.json` files (defaults to `messages` domain).
* Nested & Flat Keys: Flattens nested JSON objects into dot-separated keys (e.g. `user.welcome`).
* Locale Fallback Chain: Resolves `{locale}` (e.g. `nl_NL`) -> base language (`nl`) -> `defaultLocale` (`en`) -> raw message ID.
* Custom Translators: Implement `ITranslator` from `Orchestra.Contracts.Translation`.

## Key Features & Extension Points

| Exception                  | When Thrown                                                   |
|----------------------------|---------------------------------------------------------------|
| `InvalidResourceException` | A JSON translation catalog file contains invalid JSON syntax. |
