
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.HttpKernel.Exception;
using Orchestra.Component.Routing.Exception;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Validator;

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
                status = 422,
                title = "Validation Failed",
                violations = validationEx.Violations.Select(v => new
                {
                    propertyPath = v.PropertyPath,
                    message = v.Message
                })
            }, 422));
            return;
        }

        var (statusCode, headers) = ex switch
        {
            BadRequestHttpException => (400, null),
            AuthenticationException => (401, null),
            AccessDeniedException => (403, null),
            ResourceNotFoundException => (404, null),
            MethodNotAllowedException m => (405, new Dictionary<string, object?> { ["Allow"] = string.Join(", ", m.AllowedMethods) }),
            TooManyRequestsHttpException r => (429, new Dictionary<string, object?> { ["Retry-After"] = r.RetryAfterSeconds.ToString() }),
            _ => (500, null)
        };

        var payload = debug
            ? new { status = statusCode, error = ex.Message, type = ex.GetType().Name }
            : new { status = statusCode, error = statusCode == 404 ? "Not Found" : "Internal Server Error", type = "HttpException" };

        @event.SetResponse(new JsonResponse(payload, statusCode, headers));
    }
}