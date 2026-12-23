using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Component.AssetMapper;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.HttpFoundation.Session;
using Orchestra.Component.Messenger;
using Orchestra.Component.Scheduler;
using Orchestra.Contracts.Messenger;
using TaskScheduler = Orchestra.Component.Scheduler.TaskScheduler;

namespace Orchestra.Tests;

public class SessionAndRuntimeComponentsTests
{
    [Fact]
    public void InMemorySession_StoresValues_And_ConsumesFlashesOnce()
    {
        var storage = new SessionStorage();
        var session = storage.GetOrCreate(null);

        session.Set("user_id", 99);
        session.AddFlash("success", "Item saved!");

        var sameSession = storage.GetOrCreate(session.Id);
        Assert.Equal(99, sameSession.Get<int>("user_id"));

        var firstRead = sameSession.ConsumeFlashes();
        Assert.Single(firstRead["success"]);
        Assert.Equal("Item saved!", firstRead["success"][0]);

        var secondRead = sameSession.ConsumeFlashes();
        Assert.Empty(secondRead);
    }

    [Fact]
    public void LocalAssetMapper_ComputesContentHash_And_ResolvesPhysicalFile()
    {
        var tempAssets = Path.Combine(Path.GetTempPath(), $"orchestra_assets_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempAssets);

        try
        {
            var cssPath = Path.Combine(tempAssets, "app.css");
            File.WriteAllText(cssPath, "body { color: #111; }");

            var mapper = new LocalAssetMapper(tempAssets);
            var publicUrl = mapper.GetPublicPath("app.css");

            Assert.StartsWith("/assets/app-", publicUrl);
            Assert.EndsWith(".css", publicUrl);

            var requestedRelPath = publicUrl["/assets/".Length..];
            var resolved = mapper.ResolvePhysicalFile(requestedRelPath);
            Assert.Equal(cssPath, resolved);
        }
        finally
        {
            Directory.Delete(tempAssets, recursive: true);
        }
    }

    public record PingMessage(string Text);

    [AsMessageHandler]
    public class PingHandler(List<string> sink)
    {
        public void InvokeAsync(PingMessage msg) => sink.Add(msg.Text);
    }

    [Fact]
    public async Task TaskScheduler_DispatchesDuePeriodicTask_OntoMessageBus()
    {
        var sink = new List<string>();
        var bus = new MessageBus();
        var container = new ContainerBuilder();
        container.RegisterInstance(sink);
        container.RegisterInstance(bus);
        container.RegisterInstance<IMessageBus>(bus);
        container.Register<PingHandler>();
        container.Definitions[typeof(PingHandler)].AddTag("messenger.message_handler", new Dictionary<string, object?>
        {
            ["message"] = typeof(PingMessage),
            ["method"] = nameof(PingHandler.InvokeAsync),
            ["priority"] = 0,
            ["async"] = false
        });
        container.AddCompilerPass(new RegisterMessageHandlersPass());
        container.Compile();

        var scheduler = new TaskScheduler(bus);
        scheduler.AddTask(new RecurringTask("Ping", TimeSpan.FromMilliseconds(10), () => new PingMessage("tick")));

        await Task.Delay(25);
        var count = await scheduler.RunDueTasksAsync();

        Assert.Equal(1, count);
        Assert.Single(sink);
        Assert.Equal("tick", sink[0]);
    }
}
