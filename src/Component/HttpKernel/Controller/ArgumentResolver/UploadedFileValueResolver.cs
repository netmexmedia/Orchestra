using System.Reflection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Exception;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

public class UploadedFileValueResolver : IArgumentValueResolver
{
    public bool Supports(Request request, ParameterInfo parameter)
        => parameter.ParameterType == typeof(UploadedFile);

    public object? Resolve(Request request, ParameterInfo parameter)
    {
        var file = parameter.Name is not null
            ? request.Files.Get<UploadedFile>(parameter.Name)
            : null;

        if (file is null)
        {
            var nullability = new NullabilityInfoContext().Create(parameter);
            if (nullability.WriteState == NullabilityState.Nullable || parameter.HasDefaultValue)
                return null;

            throw new BadRequestHttpException($"Missing required uploaded file \"{parameter.Name}\".");
        }

        return file;
    }
}