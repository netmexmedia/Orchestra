namespace Orchestra.Bundle.MakerBundle.Generator;

public sealed class AuthenticatorGenerator(MakerOptions options)
{
    public async Task<GeneratorResult> GenerateAsync(string rawName, CancellationToken cancellationToken = default)
    {
        var cleaned = rawName.Replace("Authenticator", "", StringComparison.OrdinalIgnoreCase);
        var baseName = MakerHelper.ToPascalCase(cleaned);
        var className = $"{baseName}Authenticator";

        var dir = Path.Combine(options.SrcDirectory, "Security");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"{className}.cs");

        if (File.Exists(filePath))
            return GeneratorResult.Fail($"File already exists: {Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath)}");

        var code = $$"""
                     using Orchestra.Component.HttpFoundation;
                     using Orchestra.Component.Security.Authentication;
                     using Orchestra.Contracts.Security;

                     namespace {{options.RootNamespace}}.Security;

                     public sealed class {{className}}(IUserProvider userProvider) : IAuthenticator
                     {
                         public bool Supports(Request request)
                             => request.Headers.Has("X-Auth-Token");

                         public async Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
                         {
                             var token = request.Headers.Get<string>("X-Auth-Token")
                                         ?? throw new AuthenticationException("Missing authentication token.");

                             return await userProvider.LoadUserByIdentifierAsync(token, cancellationToken)
                                    ?? throw new AuthenticationException("Invalid authentication token.");
                         }
                     }
                     """;

        await File.WriteAllTextAsync(filePath, code, cancellationToken);
        return GeneratorResult.Ok($"created: {Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath)}", filePath);
    }
}
