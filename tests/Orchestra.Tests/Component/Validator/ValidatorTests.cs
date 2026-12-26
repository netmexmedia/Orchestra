using System.ComponentModel.DataAnnotations;
using Orchestra.Component.Validator;
using Orchestra.Component.Validator.Exception;
using Orchestra.Contracts.Validator;
using Xunit;

namespace Orchestra.Tests.Component.Validator;

public class ValidatorTests
{
    private sealed class UserRegistrationDto
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string EmailAddress { get; set; } = string.Empty;

        [Range(18, 120, ErrorMessage = "Age must be between 18 and 120.")]
        public int Age { get; set; }
    }

    [Fact]
    public void Validate_ReturnsCamelCasePropertyPaths_And_InvalidValues()
    {
        var validator = new DataAnnotationsValidator();
        var dto = new UserRegistrationDto { EmailAddress = "not-an-email", Age = 12 };

        var violations = validator.Validate(dto);

        Assert.Equal(2, violations.Count);
        Assert.Contains(violations, v => v.PropertyPath == "emailAddress" && v.Message == "Invalid email format." && Equals(v.InvalidValue, "not-an-email"));
        Assert.Contains(violations, v => v.PropertyPath == "age" && v.Message == "Age must be between 18 and 120." && Equals(v.InvalidValue, 12));
    }

    [Fact]
    public void Validate_ReturnsEmptyList_WhenModelIsValid()
    {
        var validator = new DataAnnotationsValidator();
        var dto = new UserRegistrationDto { EmailAddress = "ada@orchestra.dev", Age = 28 };

        var violations = validator.Validate(dto);

        Assert.Empty(violations);
        validator.ValidateAndThrow(dto);
    }

    [Fact]
    public void ValidateAndThrow_ThrowsValidationFailedException_WhenInvalid()
    {
        var validator = new DataAnnotationsValidator();
        var dto = new UserRegistrationDto { EmailAddress = "", Age = 25 };

        var ex = Assert.Throws<ValidationFailedException>(() => validator.ValidateAndThrow(dto));
        Assert.Single(ex.Violations);
        Assert.Equal("emailAddress", ex.Violations[0].PropertyPath);

        var marker = new ValidatorException("Custom error");
        Assert.IsAssignableFrom<IValidatorException>(marker);
    }
}
