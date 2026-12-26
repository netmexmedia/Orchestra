using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Service;

namespace Orchestra.Tests.Fixtures;

[AsController]
[Route("/test")]
public class TestController
{
    [Route("/items/{id<\\d+>}", methods: ["GET"])]
    public object GetItem(int id, Request request, TestConfigService config) => new
    {
        id,
        filter = request.Query.Get<string>("filter"),
        config = config.Combined
    };

    [Route("/items", methods: ["POST"])]
    [StatusCode(201)]
    public object CreateItem([MapRequestPayload] CreateItemDto dto) => dto;

    [Route("/admin", methods: ["GET"])]
    [IsGranted("ROLE_ADMIN")]
    public object AdminOnly([CurrentUser] TestUser user) => new { user = user.UserIdentifier };
    
    [Route("/account/public", methods: ["GET"])]
    [SerializerGroups("user:public")]
    public AccountModel PublicAccount() => new("dev@orchestra.dev", "VIP customer", "bcrypt$123");

    [Route("/account/admin", methods: ["GET"])]
    [SerializerGroups("user:public", "user:admin")]
    public AccountModel AdminAccount() => new("dev@orchestra.dev", "VIP customer", "bcrypt$123");
    
    [Route("/upload", methods: ["POST"])]
    public async Task<object> Upload(UploadedFile avatar, Request request)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "orchestra-uploads");
        var savedPath = await avatar.MoveAsync(tempDir);

        return new
        {
            originalName = avatar.ClientOriginalName,
            mimeType = avatar.MimeType,
            size = avatar.Size,
            title = request.Post.Get<string>("title"),
            saved = File.Exists(savedPath)
        };
    }
}
