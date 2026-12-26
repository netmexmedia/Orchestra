using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore;
using Orchestra.Bundle.EntityFrameworkBundle;
using Orchestra.Bundle.FluidBundle;
using Orchestra.Bundle.FluidBundle.DependencyInjection;
using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.MakerBundle;
using Orchestra.Bundle.MessengerBundle;
using Orchestra.Bundle.SecurityBundle;
using Orchestra.Bundle.WebProfilerBundle;

namespace OrchestraApp;

public sealed class Kernel
{
    public OrchestraKernel Inner { get; }

    public Kernel(string projectDir, bool debug)
    {
        var dbPath = Path.Combine(projectDir, "var", "data.db");
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

        var dbOptions = new DbContextOptionsBuilder<OrchestraEntityManager>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;

        var em = new OrchestraEntityManager(dbOptions, Assembly.GetExecutingAssembly());

        Inner = new OrchestraKernel()
            .LoadDotEnv(projectDir)
            .SetProjectDirectory(projectDir)
            .SetConfigDirectory(Path.Combine(projectDir, "config"))
            .SetTranslationsDirectory(Path.Combine(projectDir, "translations"))
            .SetAssetsDirectory(Path.Combine(projectDir, "assets"))
            .AddBundle<SecurityBundle>()
            .AddBundle<EntityFrameworkBundle>()
            .AddBundle<MessengerBundle>()
            .AddBundle<FluidBundle>()
            .AddBundle<WebProfilerBundle>()
            .AddBundle<MakerBundle>()
            .ConfigureServices(c =>
            {
                c.RegisterInstance(new FluidOptions(Path.Combine(projectDir, "templates"), debug));
                c.RegisterInstance<DbContext>(em);
                c.RegisterInstance(em);
            })
            .RegisterApplicationAssembly(Assembly.GetExecutingAssembly());
    }
}