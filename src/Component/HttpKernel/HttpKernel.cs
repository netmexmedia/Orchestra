using System.Reflection;
using System.Runtime.ExceptionServices;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Controller;
using Orchestra.Component.HttpKernel.Controller.ArgumentResolver;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.HttpKernel.Exception;
using Orchestra.Component.Routing.Exception;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Component.HttpKernel;

public class HttpKernel : IHttpKernel, ITerminableKernel
{
    private readonly EventDispatcher.EventDispatcher _dispatcher;
    private readonly IControllerResolver _controllerResolver;
    private readonly ArgumentResolver _argumentResolver;
    private readonly RequestStack _requestStack;

    public HttpKernel(
        EventDispatcher.EventDispatcher dispatcher,
        IOrchestraContainer container,
        ArgumentResolver argumentResolver,
        RequestStack? requestStack = null)
        : this(dispatcher, new ContainerControllerResolver(container), argumentResolver, requestStack)
    {
    }

    public HttpKernel(
        EventDispatcher.EventDispatcher dispatcher,
        IControllerResolver controllerResolver,
        ArgumentResolver argumentResolver,
        RequestStack? requestStack = null)
    {
        _dispatcher = dispatcher;
        _controllerResolver = controllerResolver;
        _argumentResolver = argumentResolver;
        _requestStack = requestStack ?? new RequestStack();
    }

    public RequestStack RequestStack => _requestStack;

    public Task<Response> HandleAsync(Request request, CancellationToken cancellationToken = default)
        => HandleAsync(request, HttpRequestType.MainRequest, catchExceptions: true, cancellationToken);

    public async Task<Response> HandleAsync(
        Request request,
        HttpRequestType requestType,
        bool catchExceptions = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        _requestStack.Push(request);

        try
        {
            // 1. kernel.request
            var requestEvent = await _dispatcher.DispatchAsync(new RequestEvent(request, requestType), cancellationToken);
            if (requestEvent.HasResponse)
            {
                return await FilterResponseAsync(requestEvent.Response!, request, requestType, cancellationToken);
            }

            // 2. Resolve Controller
            var resolved = _controllerResolver.GetController(request)
                           ?? throw new NotFoundHttpException($"Unable to find the controller for path \"{request.PathInfo}\".");


            // 3. kernel.controller
            var controllerEvent = await _dispatcher.DispatchAsync(
                new ControllerEvent(request, resolved.Instance, resolved.Method, requestType),
                cancellationToken);

            // 4. Resolve Arguments & dispatch kernel.controller_arguments
            var arguments = _argumentResolver.GetArguments(request, controllerEvent.ControllerMethod, cancellationToken);
            var argumentsEvent = await _dispatcher.DispatchAsync(
                new ControllerArgumentsEvent(
                    request,
                    controllerEvent.ControllerInstance,
                    controllerEvent.ControllerMethod,
                    arguments,
                    requestType),
                cancellationToken);

            // 5. Execute Controller
            var rawResult = argumentsEvent.ControllerMethod.Invoke(
                argumentsEvent.ControllerInstance,
                argumentsEvent.Arguments);

            rawResult = await UnwrapAsyncResultAsync(rawResult);

            // 6. kernel.view (if controller returned a DTO/record/null instead of Response)
            Response response;
            if (rawResult is Response directResponse)
            {
                response = directResponse;
            }
            else
            {
                var viewEvent = await _dispatcher.DispatchAsync(
                    new ViewEvent(request, rawResult, requestType),
                    cancellationToken);
                if (!viewEvent.HasResponse)
                {
                    throw new ControllerViewException(
                        $"Controller \"{argumentsEvent.ControllerInstance.GetType().Name}.{argumentsEvent.ControllerMethod.Name}\" must return a Response (or register a kernel.view listener).");
                }
                response = viewEvent.Response!;
            }

            // 7. kernel.response
            return await FilterResponseAsync(response, request, requestType, cancellationToken);
        }
        catch (System.Exception ex)
        {
            var actualEx = ex is TargetInvocationException tie && tie.InnerException is not null
                ? tie.InnerException
                : ex;

            if (!catchExceptions)
            {
                ExceptionDispatchInfo.Capture(actualEx).Throw();
            }

            // 8. kernel.exception
            var exceptionEvent = await _dispatcher.DispatchAsync(
                new ExceptionEvent(request, actualEx, requestType),
                cancellationToken);
            if (exceptionEvent.HasResponse)
            {
                return await FilterResponseAsync(exceptionEvent.Response!, request, requestType, cancellationToken);
            }

            ExceptionDispatchInfo.Capture(actualEx).Throw();
            throw; // unreachable
        }
        finally
        {
            await _dispatcher.DispatchAsync(new FinishRequestEvent(request, requestType), cancellationToken);
            _requestStack.Pop();
        }
    }

    public async Task TerminateAsync(Request request, Response response, CancellationToken cancellationToken = default)
    {
        await _dispatcher.DispatchAsync(new TerminateEvent(request, response), cancellationToken);
    }

    private async Task<Response> FilterResponseAsync(
        Response response,
        Request request,
        HttpRequestType requestType,
        CancellationToken cancellationToken)
    {
        var responseEvent = await _dispatcher.DispatchAsync(
            new ResponseEvent(request, response, requestType),
            cancellationToken);
        return responseEvent.Response;
    }

    private static async Task<object?> UnwrapAsyncResultAsync(object? rawResult)
    {
        if (rawResult is null)
            return null;

        if (rawResult is Task task)
        {
            await task;
            var taskType = task.GetType();
            if (taskType.IsGenericType)
            {
                var result = taskType.GetProperty("Result")?.GetValue(task);
                return result?.GetType().Name == "VoidTaskResult" ? null : result;
            }
            return null;
        }

        if (rawResult is ValueTask valueTask)
        {
            await valueTask;
            return null;
        }

        var rawType = rawResult.GetType();
        if (rawType.IsGenericType && rawType.GetGenericTypeDefinition() == typeof(ValueTask<>))
        {
            var asTaskMethod = rawType.GetMethod(nameof(ValueTask<int>.AsTask))!;
            var genericTask = (Task)asTaskMethod.Invoke(rawResult, null)!;
            await genericTask;
            return genericTask.GetType().GetProperty("Result")?.GetValue(genericTask);
        }

        return rawResult;
    }

}
