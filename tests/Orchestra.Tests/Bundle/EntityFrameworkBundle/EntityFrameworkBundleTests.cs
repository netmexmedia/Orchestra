using Microsoft.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore.Attribute;
using Orchestra.Bundle.FrameworkBundle;

namespace Orchestra.Tests.Bundle.EntityFrameworkBundle;

public sealed class EntityFrameworkBundleTests
{
    [Entity("test_notes")]
    public sealed class TestNote
    {
        [Id]
        [GeneratedValue]
        public int Id { get; set; }

        [Column(length: 100)]
        public string Title { get; set; } = string.Empty;
    }

    [Fact]
    public async Task EntityFrameworkBundle_ConfiguresSqliteFromYaml_And_PersistsEntities()
    {
        _ = typeof(Orchestra.Bundle.EntityFrameworkBundle.EntityFrameworkBundle);

        var tempProject = Path.Combine(Path.GetTempPath(), $"orchestra_ef_{Guid.NewGuid():N}");
        var configDir = Path.Combine(tempProject, "config");
        Directory.CreateDirectory(Path.Combine(configDir, "packages"));

        try
        {
            File.WriteAllText(Path.Combine(configDir, "bundles.yaml"), """
                bundles:
                  Orchestra.Bundle.FrameworkBundle.FrameworkBundle: [all]
                  Orchestra.Bundle.EntityFrameworkBundle.EntityFrameworkBundle: [all]
                """);

            File.WriteAllText(Path.Combine(configDir, "packages", "entity_framework.yaml"), """
                entity_framework:
                  dbal:
                    url: sqlite:///var/test_notes.db
                """);

            var kernel = new OrchestraKernel()
                .SetProjectDirectory(tempProject)
                .ConfigureServices(c =>
                {
                    c.Register<OrchestraEntityManager>().Factory = _ =>
                    {
                        var connStr = c.GetParameter("entity_framework.dbal.connection_string")!.ToString()!;
                        var options = new DbContextOptionsBuilder<OrchestraEntityManager>()
                            .UseSqlite(connStr)
                            .Options;
                        return new OrchestraEntityManager(options, typeof(EntityFrameworkBundleTests).Assembly);
                    };
                });

            kernel.Boot(debug: true);

            await using var em = kernel.Container.Get<OrchestraEntityManager>();
            await em.Database.EnsureCreatedAsync();

            em.Persist(new TestNote { Title = "Hello EF Core" });
            await em.FlushAsync();

            var loaded = await em.GetRepository<TestNote>().SingleAsync();
            Assert.Equal("Hello EF Core", loaded.Title);
            Assert.True(File.Exists(Path.Combine(tempProject, "var", "test_notes.db")));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(tempProject, recursive: true);
        }
    }
}
