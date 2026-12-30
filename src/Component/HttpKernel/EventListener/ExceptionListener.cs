using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.HttpKernel.Exception;
using Orchestra.Contracts.Routing.Exception;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;
using Orchestra.Contracts.Validator.Exception;

namespace Orchestra.Component.HttpKernel.EventListener;

public class ExceptionListener(bool debug = true) : IEventSubscriber
{
    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<ExceptionEvent>(OnKernelException, priority: -128);
    }

    private void OnKernelException(ExceptionEvent @event)
    {
        var ex = @event.Throwable;

        if (ex is ValidationFailedException validationEx)
        {
            @event.SetResponse(new JsonResponse(new
            {
                status = HttpStatusCodes.UnprocessableEntity,
                title = "Validation Failed",
                violations = validationEx.Violations.Select(v => new
                {
                    propertyPath = v.PropertyPath,
                    message = v.Message
                })
            }, HttpStatusCodes.UnprocessableEntity));
            return;
        }

        var (statusCode, headers) = ex switch
        {
            HttpException httpEx => (
                httpEx.StatusCode,
                httpEx.Headers.Count > 0
                    ? httpEx.Headers.ToDictionary(kv => kv.Key, kv => (object?)kv.Value)
                    : null),
            AuthenticationException => (HttpStatusCodes.Unauthorized, null),
            AccessDeniedException => (HttpStatusCodes.Forbidden, null),
            ResourceNotFoundException => (HttpStatusCodes.NotFound, null),
            MethodNotAllowedException m => (
                HttpStatusCodes.MethodNotAllowed,
                new Dictionary<string, object?> { [HttpKernelHeaders.Allow] = string.Join(", ", m.AllowedMethods) }),
            _ => (HttpStatusCodes.InternalServerError, null)
        };

        var payload = debug
            ? new { status = statusCode, error = ex.Message, type = ex.GetType().Name }
            : new { status = statusCode, error = statusCode == HttpStatusCodes.NotFound ? "Not Found" : "Internal Server Error", type = "HttpException" };

        @event.SetResponse(new JsonResponse(payload, statusCode, headers));
    }
}
