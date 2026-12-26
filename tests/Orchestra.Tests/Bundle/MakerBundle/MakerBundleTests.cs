using Orchestra.Bundle.MakerBundle;
using Orchestra.Bundle.MakerBundle.Generator;

namespace Orchestra.Tests.Bundle.MakerBundle;

public sealed class MakerBundleTests
{
    [Fact]
    public async Task Generators_CreateCommandControllerEntityAndCrudFiles()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_gen_{Guid.NewGuid():N}");
        var srcDir = Path.Combine(tempDir, "src");
        var templatesDir = Path.Combine(tempDir, "templates");
        var migrationsDir = Path.Combine(tempDir, "Migrations");
        Directory.CreateDirectory(srcDir);

        try
        {
            var options = new MakerOptions("DemoApp", srcDir, templatesDir, migrationsDir);

            var cmdRes = await new CommandGenerator(options).GenerateAsync("app:sync-users");
            Assert.True(cmdRes.Success);
            Assert.True(File.Exists(Path.Combine(srcDir, "Command", "AppSyncUsersCommand.cs")));

            var ctrlRes = await new ControllerGenerator(options).GenerateAsync("Article");
            Assert.True(ctrlRes.Success);
            var ctrlCode = await File.ReadAllTextAsync(Path.Combine(srcDir, "Controller", "ArticleController.cs"));
            Assert.Contains("[Route(\"/api/articles\")]", ctrlCode);

            var entityRes = await new EntityGenerator(options).GenerateAsync("Product",
            [
                new PropertyDefinition("Title", "string", Required: true),
                new PropertyDefinition("Price", "decimal", Required: true)
            ]);
            Assert.True(entityRes.Success);
            var entityCode = await File.ReadAllTextAsync(Path.Combine(srcDir, "Entity", "Product.cs"));
            Assert.Contains("[Entity(\"products\")]", entityCode);

            var crudRes = await new CrudGenerator(options).GenerateAsync("Product");
            Assert.True(crudRes.Success);
            Assert.True(File.Exists(Path.Combine(srcDir, "Controller", "ProductController.cs")));
            Assert.True(File.Exists(Path.Combine(templatesDir, "products", "index.html")));
            Assert.True(File.Exists(Path.Combine(templatesDir, "products", "new.html")));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
