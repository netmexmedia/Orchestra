using System.Text.Json;
using Orchestra.Component.Serializer;
using Orchestra.Component.Serializer.Exception;
using Orchestra.Contracts.Serializer;
using Xunit;

namespace Orchestra.Tests.Component.Serializer;

public class SerializerTests
{
    private sealed class UserProfile
    {
        [Groups("public", "admin")]
        public string Username { get; set; } = string.Empty;

        [Groups("admin")]
        public string Email { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = "secret";

        [Groups("public")]
        public UserProfile? Manager { get; set; }
    }

    [Fact]
    public void Serialize_FiltersPropertiesByGroups_And_UsesCamelCase()
    {
        var serializer = new GroupAwareJsonSerializer();
        var user = new UserProfile
        {
            Username = "ada",
            Email = "ada@orchestra.dev",
            PasswordHash = "hashed"
        };

        var publicJson = serializer.Serialize(user, ["public"]);
        using var publicDoc = JsonDocument.Parse(publicJson);

        Assert.Equal("ada", publicDoc.RootElement.GetProperty("username").GetString());
        Assert.False(publicDoc.RootElement.TryGetProperty("email", out _));
        Assert.False(publicDoc.RootElement.TryGetProperty("passwordHash", out _));

        var adminJson = serializer.Serialize(user, ["admin"]);
        using var adminDoc = JsonDocument.Parse(adminJson);

        Assert.Equal("ada", adminDoc.RootElement.GetProperty("username").GetString());
        Assert.Equal("ada@orchestra.dev", adminDoc.RootElement.GetProperty("email").GetString());
    }

    [Fact]
    public void Serialize_HandlesCircularReferencesSafely()
    {
        var serializer = new GroupAwareJsonSerializer();
        var alice = new UserProfile { Username = "alice" };
        var bob = new UserProfile { Username = "bob", Manager = alice };
        alice.Manager = bob;

        var json = serializer.Serialize(alice, ["public"]);
        using var doc = JsonDocument.Parse(json);

        Assert.Equal("alice", doc.RootElement.GetProperty("username").GetString());
        Assert.Equal("bob", doc.RootElement.GetProperty("manager").GetProperty("username").GetString());
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("manager").GetProperty("manager").ValueKind);
    }

    [Fact]
    public void Deserialize_ParsesJson_And_ThrowsSerializationExceptionOnInvalidInput()
    {
        var serializer = new GroupAwareJsonSerializer();
        var dto = serializer.Deserialize<UserProfile>("{\"username\":\"grace\",\"email\":\"grace@orchestra.dev\"}");

        Assert.NotNull(dto);
        Assert.Equal("grace", dto!.Username);

        var ex = Assert.Throws<SerializationException>(() => serializer.Deserialize<UserProfile>("{bad-json"));
        Assert.IsAssignableFrom<ISerializerException>(ex);
    }
}
