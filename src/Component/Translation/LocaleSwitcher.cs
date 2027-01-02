using Orchestra.Contracts.Service;
using Orchestra.Contracts.Translation;

namespace Orchestra.Component.Translation;

public class LocaleSwitcher : ILocaleAware, IResettable
{
    private readonly ITranslator _translator;
    private readonly IReadOnlyList<ILocaleAware> _localeAwareServices;
    private readonly string _originalLocale;

    public string Locale
    {
        get => _translator.Locale;
        set => SetLocale(value);
    }

    public LocaleSwitcher(ITranslator translator, IEnumerable<ILocaleAware>? localeAwareServices = null)
    {
        _translator = translator ?? throw new ArgumentNullException(nameof(translator));
        _originalLocale = translator.Locale;
        _localeAwareServices = localeAwareServices?.ToArray() ?? [];
    }

    public void SetLocale(string locale)
    {
        LocaleValidator.AssertValidLocale(locale);
        _translator.Locale = locale;
        foreach (var service in _localeAwareServices)
        {
            if (!ReferenceEquals(service, this))
            {
                service.Locale = locale;
            }
        }
    }

    public T RunWithLocale<T>(string locale, Func<T> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var previous = Locale;
        SetLocale(locale);
        try
        {
            return callback();
        }
        finally
        {
            SetLocale(previous);
        }
    }

    public IDisposable UseLocale(string locale)
    {
        var previous = Locale;
        SetLocale(locale);
        return new LocaleScope(this, previous);
    }

    public void Reset() => SetLocale(_originalLocale);

    private sealed class LocaleScope(LocaleSwitcher switcher, string previousLocale) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                switcher.SetLocale(previousLocale);
            }
        }
    }
}
