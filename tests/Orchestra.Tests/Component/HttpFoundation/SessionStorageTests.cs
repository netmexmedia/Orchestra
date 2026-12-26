using Orchestra.Component.HttpFoundation.Session;

namespace Orchestra.Tests.Component.HttpFoundation;

public sealed class SessionStorageTests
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
}