using Orchestra.Component.HttpKernel.Event;
using Orchestra.Contracts.Translation;

namespace Orchestra.Bundle.FrameworkBundle.EventListener;

internal sealed class LocaleListener(ITranslator translator)
{
    private const string QueryParameter = "locale";
    private const string SessionKey = "_locale";

    public void OnKernelRequest(RequestEvent @event)
    {
        var queryLocale = @event.Request.Query.Get<string>(QueryParameter);
        if (!string.IsNullOrWhiteSpace(queryLocale))
        {
            @event.Request.Session?.Set(SessionKey, queryLocale);
            translator.Locale = queryLocale;
            return;
        }

        var sessionLocale = @event.Request.Session?.Get<string>(SessionKey);
        if (!string.IsNullOrWhiteSpace(sessionLocale))
            translator.Locale = sessionLocale;
    }
}