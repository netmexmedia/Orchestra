using Orchestra.Component.DependencyInjection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Controller.ArgumentResolver;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Routing.Exception;
using Orchestra.Component.Routing.Loader;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Component.HttpKernel;

public class HttpKernel(
    EventDispatcher.EventDispatcher dispatcher,
    IOrchestraContainer container,
    ArgumentResolver argumentResolver) : IHttpKernel<Request, Response>
{
    public async Task<Response> HandleAsync(Request request, CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. kernel.request
            var requestEvent = await dispatcher.DispatchAsync(new RequestEvent(request), cancellationToken);
            if (requestEvent.HasResponse)
            {
                return await FilterResponseAsync(requestEvent.Response!, request, cancellationToken);
            }

            // 2. Resolve Controller
            var controllerRef = request.Attributes.Get<ControllerReference>("_controller")
                ?? throw new ResourceNotFoundException($"Unable to find the controller for path \"{request.PathInfo}\".");

            var controllerInstance = container.Get(controllerRef.ControllerType);

            // 3. kernel.controller
            var controllerEvent = await dispatcher.DispatchAsync(
                new ControllerEvent(request, controllerInstance, controllerRef.Method),
                cancellationToken);

            // 4. Resolve Arguments & Execute Controller
            var arguments = argumentResolver.GetArguments(request, controllerEvent.ControllerMethod);
            var rawResult = controllerEvent.ControllerMethod.Invoke(controllerEvent.ControllerInstance, arguments);

            if (rawResult is Task task)
            {
                await task;
                var resultProperty = task.GetType().GetProperty("Result");
                rawResult = resultProperty?.GetValue(task);
            }

            // 5. kernel.view (if controller returned a DTO/record instead of Response)
            Response response;
            if (rawResult is Response directResponse)
            {
                response = directResponse;
            }
            else
            {
                var viewEvent = await dispatcher.DispatchAsync(new ViewEvent(request, rawResult), cancellationToken);
                if (!viewEvent.HasResponse)
                {
                    throw new InvalidOperationException(
                        $"Controller \"{controllerRef.ControllerType.Name}.{controllerRef.Method.Name}\" must return a Response (or register a kernel.view listener).");
                }
                response = viewEvent.Response!;
            }

            // 6. kernel.response
            return await FilterResponseAsync(response, request, cancellationToken);
        }
        catch (System.Exception ex)
        {
            // Unwrap TargetInvocationException thrown by MethodInfo.Invoke
            var actualEx = ex is System.Reflection.TargetInvocationException tie && tie.InnerException is not null
                ? tie.InnerException
                : ex;

            // 7. kernel.exception
            var exceptionEvent = await dispatcher.DispatchAsync(new ExceptionEvent(request, actualEx), cancellationToken);
            if (exceptionEvent.HasResponse)
            {
                return await FilterResponseAsync(exceptionEvent.Response!, request, cancellationToken);
            }

            throw;
        }
    }

    private async Task<Response> FilterResponseAsync(Response response, Request request, CancellationToken cancellationToken)
    {
        var responseEvent = await dispatcher.DispatchAsync(new ResponseEvent(request, response), cancellationToken);
        return responseEvent.Response;
    }
}
