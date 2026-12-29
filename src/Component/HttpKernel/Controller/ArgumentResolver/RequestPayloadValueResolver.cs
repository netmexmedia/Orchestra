using System.Reflection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.HttpKernel.Exception;
using Orchestra.Contracts.Validator;
using Orchestra.Contracts.Validator.Exception;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

public class RequestPayloadValueResolver(IValidator validator) : IArgumentValueResolver
{
    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public bool Supports(Request request, ParameterInfo parameter)
        => parameter.GetCustomAttribute<MapRequestPayloadAttribute>() is not null;

    public object? Resolve(Request request, ParameterInfo parameter)
    {
        var attr = parameter.GetCustomAttribute<MapRequestPayloadAttribute>()!;

        var contentType = request.Headers.Get<string>(HttpHeaders.ContentType);
        if (!string.IsNullOrWhiteSpace(contentType) && !IsJsonMediaType(contentType))
        {
            throw new UnsupportedMediaTypeHttpException($"Unsupported Content-Type \"{contentType}\". Expected JSON.");
        }

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new BadRequestHttpException("Request body cannot be empty.");
        }

        object? dto;
        try
        {
            dto = System.Text.Json.JsonSerializer.Deserialize(request.Content, parameter.ParameterType, JsonOptions);
        }
        catch (System.Text.Json.JsonException ex)
        {
            throw new BadRequestHttpException($"Invalid JSON payload: {ex.Message}", ex);
        }

        if (dto is null)
        {
            throw new BadRequestHttpException("Could not deserialize request body.");
        }

        if (attr.Validate)
        {
            var violations = validator.Validate(dto);
            if (violations.Count > 0)
            {
                throw new ValidationFailedException(violations);
            }
        }

        return dto;
    }

    private static bool IsJsonMediaType(string contentType)
    {
        var mediaType = contentType.Split(';', 2)[0].Trim();
        return mediaType.Equals(MediaTypes.ApplicationJson, StringComparison.OrdinalIgnoreCase) ||
               mediaType.EndsWith("+json", StringComparison.OrdinalIgnoreCase);
    }
}
