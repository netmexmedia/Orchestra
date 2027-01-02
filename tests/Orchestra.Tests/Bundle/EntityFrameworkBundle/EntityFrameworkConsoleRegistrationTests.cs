using Microsoft.Data.Sqlite;
using Orchestra.Bridge.EntityFrameworkCore;
using Orchestra.Bundle.FrameworkBundle;
using Xunit;

namespace Orchestra.Tests.Bundle.EntityFrameworkBundle;

public class EntityFrameworkConsoleRegistrationTests
{
    [Fact]
    public async Task EntityFrameworkBundle_RegistersAllEfConsoleCommands()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_ef_cli_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(tempDir, "config"));

        OrchestraKernel? kernel = null;
        try
        {
            kernel = new OrchestraKernel()
                .SetProjectDirectory(tempDir)
                .AddBundle<Orchestra.Bundle.EntityFrameworkBundle.EntityFrameworkBundle>();

            var console = kernel.BootConsole();

            Assert.Equal(0, await console.RunAsync(["ef:schema:create"]));
            Assert.Equal(0, await console.RunAsync(["ef:migrations:status"]));
            Assert.Equal(0, await console.RunAsync(["ef:fixtures:load"]));

            SqliteConnection.ClearAllPools();
            Assert.Equal(0, await console.RunAsync(["ef:schema:drop", "--force"]));
        }
        finally
        {
            if (kernel is not null && kernel.Container.Has(typeof(OrchestraEntityManager)))
            {
                await kernel.Container.Get<OrchestraEntityManager>().DisposeAsync();
            }

            SqliteConnection.ClearAllPools();
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}