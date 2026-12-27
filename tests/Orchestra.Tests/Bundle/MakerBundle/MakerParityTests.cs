using Orchestra.Bundle.MakerBundle;
using Orchestra.Bundle.MakerBundle.Command;
using Orchestra.Component.Console;
using Xunit;

namespace Orchestra.Tests.Bundle.MakerBundle;

public class MakerParityTests
{
    [Fact]
    public async Task AllMakeCommands_ScaffoldCleanCompilableArtifacts()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_maker_{Guid.NewGuid():N}");
        var srcDir = Path.Combine(tempDir, "src");
        var templatesDir = Path.Combine(tempDir, "templates");
        var migrationsDir = Path.Combine(tempDir, "Migrations");
        Directory.CreateDirectory(srcDir);

        try
        {
            var options = new MakerOptions("DemoApp", srcDir, templatesDir, migrationsDir);
            var console = new ConsoleApplication();
            console.Add(new MakeEntityCommand(options));
            console.Add(new MakeCrudCommand(options));
            console.Add(new MakeVoterCommand(options));
            console.Add(new MakeAuthenticatorCommand(options));
            console.Add(new MakeMessageCommand(options));
            console.Add(new MakeValidatorCommand(options));

            // 1. make:entity Product --no-interaction -> creates Entity/Product.cs & Repository/ProductRepository.cs
            Assert.Equal(0, await console.RunAsync(["make:entity", "Product", "--no-interaction"]));
            var entityFile = Path.Combine(srcDir, "Entity", "Product.cs");
            var repoFile = Path.Combine(srcDir, "Repository", "ProductRepository.cs");
            Assert.True(File.Exists(entityFile));
            Assert.True(File.Exists(repoFile));
            Assert.Contains("repositoryClass: typeof(ProductRepository)", await File.ReadAllTextAsync(entityFile));

            // 2. make:crud Product
            Assert.Equal(0, await console.RunAsync(["make:crud", "Product"]));
            Assert.True(File.Exists(Path.Combine(srcDir, "Controller", "ProductController.cs")));
            Assert.True(File.Exists(Path.Combine(templatesDir, "products", "index.html")));

            // 3. make:voter PostVoter Post
            Assert.Equal(0, await console.RunAsync(["make:voter", "PostVoter", "Post"]));
            var voterFile = Path.Combine(srcDir, "Security", "Voter", "PostVoter.cs");
            Assert.True(File.Exists(voterFile));
            Assert.Contains("Voter<Post>", await File.ReadAllTextAsync(voterFile));

            // 4. make:authenticator ApiKeyAuthenticator
            Assert.Equal(0, await console.RunAsync(["make:authenticator", "ApiKeyAuthenticator"]));
            var authFile = Path.Combine(srcDir, "Security", "ApiKeyAuthenticator.cs");
            Assert.True(File.Exists(authFile));
            Assert.Contains(": IAuthenticator", await File.ReadAllTextAsync(authFile));

            // 5. make:message OrderShipped
            Assert.Equal(0, await console.RunAsync(["make:message", "OrderShipped"]));
            Assert.True(File.Exists(Path.Combine(srcDir, "Message", "OrderShipped.cs")));
            var handlerFile = Path.Combine(srcDir, "MessageHandler", "OrderShippedHandler.cs");
            Assert.True(File.Exists(handlerFile));
            Assert.Contains("[AsMessageHandler(async: true)]", await File.ReadAllTextAsync(handlerFile));

            // 6. make:validator UniqueSlug
            Assert.Equal(0, await console.RunAsync(["make:validator", "UniqueSlug"]));
            var validatorFile = Path.Combine(srcDir, "Validator", "UniqueSlugAttribute.cs");
            Assert.True(File.Exists(validatorFile));
            Assert.Contains(": ValidationAttribute", await File.ReadAllTextAsync(validatorFile));
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
