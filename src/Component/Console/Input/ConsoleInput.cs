namespace Orchestra.Component.Console.Input;

public class ConsoleInput : ArgvInput
{
    public IReadOnlyList<string> RawArguments => RawTokens;

    public ConsoleInput(
        string[] args,
        IReadOnlyList<ArgumentDefinition>? definitions = null,
        IReadOnlyList<OptionDefinition>? optionDefs = null)
        : base(args, definitions is null && optionDefs is null ? null : BuildDefinition(definitions, optionDefs))
    {
        if (definitions is not null || optionDefs is not null)
            Validate();
    }

    public ConsoleInput(string[] args, InputDefinition definition)
        : base(args, definition)
    {
        Validate();
    }

    public string? GetArgument(string name, string? defaultValue = null)
    {
        if (!base.HasArgument(name))
            return defaultValue;

        var val = base.GetArgument(name);
        return val is not null ? val.ToString() : defaultValue;
    }

    public string? GetArgument(int index, string? defaultValue = null)
    {
        var nonOptionArgs = RawTokens
            .TakeWhile(t => t != "--")
            .Where(t => !t.StartsWith('-'))
            .Concat(RawTokens.SkipWhile(t => t != "--").Skip(1))
            .ToList();

        return index >= 0 && index < nonOptionArgs.Count ? nonOptionArgs[index] : defaultValue;
    }

    public IReadOnlyList<string> GetArrayArgument(string name)
        => base.GetArgument(name) as IReadOnlyList<string> ?? [];

    public new bool GetOption(string name)
    {
        if (!base.HasOption(name))
            return false;

        var val = base.GetOption(name);
        return val is true || (val is string s && !string.IsNullOrEmpty(s) && !string.Equals(s, "false", StringComparison.OrdinalIgnoreCase));
    }

    public string? GetOptionValue(string name, string? defaultValue = null)
    {
        if (!base.HasOption(name))
            return defaultValue;

        var val = base.GetOption(name);
        return val is bool ? defaultValue : val?.ToString() ?? defaultValue;
    }

    public IReadOnlyList<string> GetArrayOption(string name)
        => base.GetOption(name) as IReadOnlyList<string> ?? [];

    public new bool HasOption(string optionName)
        => base.HasOption(optionName) && GetOption(optionName);

    public bool IsOptionDefined(string optionName)
        => base.HasOption(optionName);

    private static InputDefinition BuildDefinition(
        IReadOnlyList<ArgumentDefinition>? definitions,
        IReadOnlyList<OptionDefinition>? optionDefs)
    {
        var def = new InputDefinition();
        if (definitions is not null)
        {
            foreach (var arg in definitions)
            {
                def.AddArgument(new InputArgument(
                    arg.Name,
                    arg.Required ? InputArgumentMode.Required : InputArgumentMode.Optional,
                    arg.Description,
                    arg.DefaultValue));
            }
        }

        if (optionDefs is not null)
        {
            foreach (var opt in optionDefs)
            {
                def.AddOption(new InputOption(
                    opt.Name,
                    opt.Shortcut,
                    opt.Mode,
                    opt.Description,
                    opt.DefaultValue));
            }
        }

        return def;
    }
}
