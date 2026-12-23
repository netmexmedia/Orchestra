using System.Reflection;
using System.Text.Json;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.HttpKernel.Exception;
using Orchestra.Contracts.Validator;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

public class RequestPayloadValueResolver(IValidator validator) : IArgumentValueResolver
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public bool Supports(Request request, ParameterInfo parameter)
        => parameter.GetCustomAttribute<MapRequestPayloadAttribute>() is not null;

    public object? Resolve(Request request, ParameterInfo parameter)
    {
        var attr = parameter.GetCustomAttribute<MapRequestPayloadAttribute>()!;

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new BadRequestHttpException("Request body cannot be empty.");
        }

        object? dto;
        try
        {
            dto = JsonSerializer.Deserialize(request.Content, parameter.ParameterType, JsonOptions);
        }
        catch (JsonException ex)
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
}