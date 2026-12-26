using System.ComponentModel.DataAnnotations;

namespace Orchestra.Tests.Fixtures;

public record CreateItemDto(
    [property: Required, MinLength(3)] string Name,
    [property: Required, EmailAddress] string Email
);
