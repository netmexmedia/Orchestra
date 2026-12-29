using System.ComponentModel.DataAnnotations;
using Orchestra.Component.Validator;
using Orchestra.Component.Validator.Constraints;
using Orchestra.Component.Validator.Exception;
using Orchestra.Contracts.Validator;
using Orchestra.Contracts.Validator.Exception;
using Range = Orchestra.Component.Validator.Constraints.Range;
using Regex = Orchestra.Component.Validator.Constraints.Regex;
using Url = Orchestra.Component.Validator.Constraints.Url;

namespace Orchestra.Tests.Component.Validator;

public class ValidatorTests
{
    private sealed class LegacyUserRegistrationDto
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string EmailAddress { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Range(18, 120, ErrorMessage = "Age must be between 18 and 120.")]
        public int Age { get; set; }
    }

    private sealed class AddressDto
    {
        [NotBlank(Message = "Street is required.")]
        public string Street { get; set; } = string.Empty;

        [Regex(@"^\d{4}\s?[A-Z]{2}$", Message = "Invalid postal code.")]
        public string PostalCode { get; set; } = string.Empty;
    }

    [Callback(nameof(ValidatePasswords))]
    private sealed class AccountRegistrationDto
    {
        [NotBlank]
        [Orchestra.Component.Validator.Constraints.Length(Min = 3, Max = 20)]
        public string Username { get; set; } = string.Empty;

        [NotBlank]
        [Email(Mode = EmailValidationMode.Strict)]
        public string Email { get; set; } = string.Empty;

        [Orchestra.Component.Validator.Constraints.Range(Min = 18, Max = 120)]
        public int Age { get; set; }

        [Orchestra.Component.Validator.Constraints.Url]
        public string? Website { get; set; }

        [Uuid(Versions = [4])]
        public string? CorrelationId { get; set; }

        [Choice("user", "admin", "editor")]
        public string Role { get; set; } = "user";

        [IsTrue]
        public bool AcceptedTerms { get; set; }

        [IsFalse]
        public bool IsSuspended { get; set; }

        [Count(Min = 1, Max = 3)]
        [Valid]
        public List<AddressDto> Addresses { get; set; } = [];

        public string Password { get; set; } = string.Empty;

        public string ConfirmPassword { get; set; } = string.Empty;

        public void ValidatePasswords(IExecutionContext context)
        {
            if (Password.Length > 0 && Password.Contains(Username, StringComparison.OrdinalIgnoreCase) && Username.Length > 0)
            {
                context.BuildViolation("Password cannot contain username.")
                    .AtPath("password")
                    .AddViolation();
            }

            if (Password != ConfirmPassword)
            {
                context.BuildViolation("Passwords must match.")
                    .AtPath("confirmPassword")
                    .AddViolation();
            }
        }
    }

    private sealed class GroupedProfileDto
    {
        [NotBlank(Groups = ["Default", "Registration"])]
        public string Name { get; set; } = string.Empty;

        [NotBlank(Groups = ["Strict"])]
        [Orchestra.Component.Validator.Constraints.Length(Min = 10, Groups = ["Strict"])]
        public string Bio { get; set; } = string.Empty;
    }

    private sealed class CyclicNode
    {
        [NotBlank]
        public string Label { get; set; } = "root";

        [Valid]
        public CyclicNode? Next { get; set; }
    }

    [Fact]
    public void DataAnnotationsValidator_ReturnsCamelCasePropertyPaths_And_ThrowsWhenInvalid()
    {
        var validator = new DataAnnotationsValidator();
        var invalidDto = new LegacyUserRegistrationDto { EmailAddress = "not-an-email", Age = 12 };

        var violations = validator.Validate(invalidDto);
        Assert.Equal(2, violations.Count);
        Assert.Contains(violations, v => v.PropertyPath == "emailAddress" && v.Message == "Invalid email format." && Equals(v.InvalidValue, "not-an-email"));
        Assert.Contains(violations, v => v.PropertyPath == "age" && v.Message == "Age must be between 18 and 120." && Equals(v.InvalidValue, 12));

        var ex = Assert.Throws<ValidationFailedException>(() => validator.ValidateAndThrow(invalidDto));
        Assert.Equal(2, ex.Violations.Count);

        var validDto = new LegacyUserRegistrationDto { EmailAddress = "ada@orchestra.dev", Age = 28 };
        Assert.Empty(validator.Validate(validDto));
        validator.ValidateAndThrow(validDto);
    }

    [Fact]
    public void RecursiveValidator_ValidatesNestedObjectsCollectionsAndCallbacks()
    {
        var validator = Validation.CreateValidator();
        var dto = new AccountRegistrationDto
        {
            Username = "ada",
            Email = "bad-email",
            Age = 15,
            Website = "ftp://invalid.local",
            CorrelationId = "not-a-uuid",
            Role = "superuser",
            AcceptedTerms = false,
            IsSuspended = true,
            Addresses = [new AddressDto { Street = "", PostalCode = "INVALID" }],
            Password = "ada-secret-password",
            ConfirmPassword = "different-password"
        };

        var violations = validator.Validate(dto);

        Assert.Contains(violations, v => v.PropertyPath == "email" && v.Code == Email.InvalidFormatError);
        Assert.Contains(violations, v => v.PropertyPath == "age" && v.Code == Range.NotInRangeError);
        Assert.Contains(violations, v => v.PropertyPath == "website" && v.Code == Url.InvalidUrlError);
        Assert.Contains(violations, v => v.PropertyPath == "correlationId" && v.Code == Uuid.InvalidCharactersError);
        Assert.Contains(violations, v => v.PropertyPath == "role" && v.Code == Choice.NoSuchChoiceError);
        Assert.Contains(violations, v => v.PropertyPath == "acceptedTerms" && v.Code == IsTrue.NotTrueError);
        Assert.Contains(violations, v => v.PropertyPath == "isSuspended" && v.Code == IsFalse.NotFalseError);
        Assert.Contains(violations, v => v.PropertyPath == "addresses[0].street" && v.Code == NotBlank.IsBlankError);
        Assert.Contains(violations, v => v.PropertyPath == "addresses[0].postalCode" && v.Code == Regex.RegexFailedError);
        Assert.Contains(violations, v => v.PropertyPath == "password" && v.Message == "Password cannot contain username.");
        Assert.Contains(violations, v => v.PropertyPath == "confirmPassword" && v.Message == "Passwords must match.");
    }

    [Fact]
    public void RecursiveValidator_PassesValidGraph_And_SkipsNullOrEmptyOptionalFields()
    {
        var validator = Validation.CreateValidator();
        var dto = new AccountRegistrationDto
        {
            Username = "ada_lovelace",
            Email = "ada@orchestra.dev",
            Age = 36,
            Website = null,
            CorrelationId = Guid.NewGuid().ToString("D"),
            Role = "admin",
            AcceptedTerms = true,
            IsSuspended = false,
            Addresses = [new AddressDto { Street = "10 Downing St", PostalCode = "8441 AA" }],
            Password = "correct-horse-battery-staple",
            ConfirmPassword = "correct-horse-battery-staple"
        };

        var violations = validator.Validate(dto);
        Assert.Empty(violations);
    }

    [Fact]
    public void RecursiveValidator_SupportsComparisonAndBlankConstraints()
    {
        var validator = Validation.CreateValidator();

        Assert.Empty(validator.ValidateValue(10, [new GreaterThan(5), new GreaterThanOrEqual(10), new LessThan(20), new LessThanOrEqual(10), new EqualTo(10), new NotEqualTo(9)]));
        Assert.Single(validator.ValidateValue(5, [new GreaterThan(5)]));
        Assert.Single(validator.ValidateValue(11, [new LessThanOrEqual(10)]));
        Assert.Single(validator.ValidateValue("abc", [new Blank()]));
        Assert.Empty(validator.ValidateValue("", [new Blank()]));
        Assert.Single(validator.ValidateValue(null, [new NotNull()]));
    }

    [Fact]
    public void RecursiveValidator_SupportsValidationGroups_And_GroupSequenceShortCircuiting()
    {
        var validator = Validation.CreateValidator();
        var profile = new GroupedProfileDto { Name = "", Bio = "   " };

        var defaultViolations = validator.Validate(profile);
        Assert.Single(defaultViolations);
        Assert.Equal("name", defaultViolations[0].PropertyPath);

        var sequence = new GroupSequence("Default", "Strict");
        var sequenceViolations = validator.Validate(profile, sequence);
        Assert.Single(sequenceViolations);
        Assert.Equal("name", sequenceViolations[0].PropertyPath);

        profile.Name = "Ada";
        var secondStepViolations = validator.Validate(profile, sequence);
        Assert.Equal(2, secondStepViolations.Count);
        Assert.All(secondStepViolations, v => Assert.Equal("bio", v.PropertyPath));
    }

    [Fact]
    public void RecursiveValidator_PreventsInfiniteRecursion_OnCyclicObjectGraphs()
    {
        var validator = Validation.CreateValidator();
        var a = new CyclicNode { Label = "A" };
        var b = new CyclicNode { Label = "B", Next = a };
        a.Next = b;

        var violations = validator.Validate(a);
        Assert.Empty(violations);
    }

    [Fact]
    public void RecursiveValidator_SupportsPropertyAndValueValidation_And_ThrowsOnInvalidDefinitions()
    {
        var validator = Validation.CreateValidator();

        var valueViolations = validator.ValidateValue("abc", [new Length { Min = 5 }, new Regex(@"^\d+$")]);
        Assert.Equal(2, valueViolations.Count);

        var propViolations = validator.ValidatePropertyValue(typeof(AddressDto), nameof(AddressDto.PostalCode), "1234AB");
        Assert.Empty(propViolations);

        Assert.Throws<NoSuchMetadataException>(() => validator.ValidateProperty(new AddressDto(), "UnknownProp"));
        Assert.Throws<ConstraintDefinitionException>(() => validator.ValidateValue("abc", [new Regex("[unclosed")]));
        Assert.Throws<UnexpectedTypeException>(() => validator.ValidateValue(123, [new Email()]));
        Assert.IsAssignableFrom<IValidatorException>(new ValidatorException("test"));
    }
}
