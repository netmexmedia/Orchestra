using Orchestra.Component.Console.Exception;

namespace Orchestra.Component.Console.Input;

public class InputDefinition
{
    private readonly Dictionary<string, InputArgument> _arguments = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, InputOption> _options = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _shortcuts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _negations = new(StringComparer.OrdinalIgnoreCase);
    private int _requiredCount;
    private bool _hasAnArrayArgument;
    private bool _hasOptional;

    public IReadOnlyDictionary<string, InputArgument> Arguments => _arguments;
    public IReadOnlyDictionary<string, InputOption> Options => _options;

    public InputDefinition(IEnumerable<InputArgument>? arguments = null, IEnumerable<InputOption>? options = null)
    {
        if (arguments is not null)
            SetArguments(arguments);
        if (options is not null)
            SetOptions(options);
    }

    public void SetArguments(IEnumerable<InputArgument> arguments)
    {
        _arguments.Clear();
        _requiredCount = 0;
        _hasOptional = false;
        _hasAnArrayArgument = false;
        AddArguments(arguments);
    }

    public void AddArguments(IEnumerable<InputArgument> arguments)
    {
        foreach (var argument in arguments)
            AddArgument(argument);
    }

    public void AddArgument(InputArgument argument)
    {
        if (_arguments.ContainsKey(argument.Name))
            throw new LogicException($"An argument with name \"{argument.Name}\" already exists.");

        if (_hasAnArrayArgument)
            throw new LogicException("Cannot add an argument after an array argument.");

        if (argument.IsRequired && _hasOptional)
            throw new LogicException("Cannot add a required argument after an optional one.");

        if (argument.IsArray)
            _hasAnArrayArgument = true;

        if (argument.IsRequired)
            _requiredCount++;
        else
            _hasOptional = true;

        _arguments[argument.Name] = argument;
    }

    public InputArgument GetArgument(string name)
    {
        if (!_arguments.TryGetValue(name, out var argument))
            throw new InvalidArgumentException($"The \"{name}\" argument does not exist.");

        return argument;
    }

    public InputArgument GetArgument(int index)
    {
        if (index < 0 || index >= _arguments.Count)
            throw new InvalidArgumentException($"The \"{index}\" argument does not exist.");

        return _arguments.Values.ElementAt(index);
    }

    public bool HasArgument(string name) => _arguments.ContainsKey(name);

    public int ArgumentCount => _hasAnArrayArgument ? int.MaxValue : _arguments.Count;

    public int ArgumentRequiredCount => _requiredCount;

    public void SetOptions(IEnumerable<InputOption> options)
    {
        _options.Clear();
        _shortcuts.Clear();
        _negations.Clear();
        AddOptions(options);
    }

    public void AddOptions(IEnumerable<InputOption> options)
    {
        foreach (var option in options)
            AddOption(option);
    }

    public void AddOption(InputOption option)
    {
        if (_options.TryGetValue(option.Name, out var existing) && existing != option)
            throw new LogicException($"An option named \"{option.Name}\" already exists.");

        if (_negations.ContainsKey(option.Name))
            throw new LogicException($"An option named \"{option.Name}\" already exists.");

        if (option.IsNegatable)
        {
            var negationName = $"no-{option.Name}";
            if (_options.ContainsKey(negationName) || _negations.ContainsKey(negationName))
                throw new LogicException($"An option named \"{negationName}\" already exists.");

            _negations[negationName] = option.Name;
        }

        foreach (var shortcut in option.GetShortcuts())
        {
            if (_shortcuts.TryGetValue(shortcut, out var existingOpt) && !_options[existingOpt].Equals(option))
                throw new LogicException($"An option with shortcut \"{shortcut}\" already exists.");

            _shortcuts[shortcut] = option.Name;
        }

        _options[option.Name] = option;
    }

    public InputOption GetOption(string name)
    {
        if (!_options.TryGetValue(name, out var option))
            throw new InvalidOptionException($"The \"--{name}\" option does not exist.");

        return option;
    }

    public bool HasOption(string name) => _options.ContainsKey(name);

    public bool HasShortcut(string shortcut) => _shortcuts.ContainsKey(shortcut);

    public InputOption GetOptionForShortcut(string shortcut)
        => GetOption(ShortcutToName(shortcut));

    public string ShortcutToName(string shortcut)
    {
        if (!_shortcuts.TryGetValue(shortcut, out var name))
            throw new InvalidOptionException($"The \"-{shortcut}\" option does not exist.");

        return name;
    }

    public bool HasNegation(string name) => _negations.ContainsKey(name);

    public string NegationToName(string negation)
    {
        if (!_negations.TryGetValue(negation, out var name))
            throw new InvalidOptionException($"The \"--{negation}\" option does not exist.");

        return name;
    }

    public string GetSynopsis(bool shortSynopsis = false)
    {
        var elements = new List<string>();
        if (shortSynopsis && _options.Count > 0)
            elements.Add("[options]");
        else if (!shortSynopsis)
        {
            foreach (var option in _options.Values)
            {
                var value = "";
                if (option.AcceptValue)
                {
                    var placeholder = option.Name.ToUpperInvariant();
                    value = option.IsValueOptional ? $"[={placeholder}]" : $"={placeholder}";
                }
                var shortcut = string.IsNullOrEmpty(option.Shortcut) ? "" : $"-{option.Shortcut}|";
                var negation = option.IsNegatable ? $"|--no-{option.Name}" : "";
                elements.Add($"[{shortcut}--{option.Name}{value}{negation}]");
            }
        }

        if (elements.Count > 0 && _arguments.Count > 0)
            elements.Add("[--]");

        var tail = "";
        foreach (var argument in _arguments.Values)
        {
            var element = $"<{argument.Name}>";
            if (argument.IsArray)
                element += "...";

            if (!argument.IsRequired)
            {
                element = "[" + element;
                tail += "]";
            }

            elements.Add(element);
        }

        return string.Join(' ', elements) + tail;
    }
}
