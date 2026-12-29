using System.Numerics;
using Orchestra.Component.Serializer.Encoder;
using Orchestra.Component.Serializer.Mapping;
using Orchestra.Component.Serializer.Mapping.Loader;
using Orchestra.Component.Serializer.NameConverter;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Attribute;
using Orchestra.Contracts.Serializer.Exception;
using Xunit;

namespace Orchestra.Tests.Component.Serializer;

public class SerializerTests
{
    #region Fixtures

    private enum UserRole
    {
        Guest = 0,
        Member = 1,
        Admin = 2
    }

    private sealed class UserDto
    {
        [Groups("public", "admin")]
        public int Id { get; set; }

        [Groups("public")]
        [Groups("admin")]
        [SerializedName("full_name")]
        public string FullName { get; set; } = string.Empty;

        [Groups("admin")]
        public string Email { get; set; } = string.Empty;

        [Ignore]
        [Groups("admin")]
        public string PasswordHash { get; set; } = "secret";

        [Groups("public", "admin")]
        public UserRole Role { get; set; } = UserRole.Member;

        [Groups("admin")]
        public DateOnly BirthDate { get; set; }

        [Groups("admin")]
        public TimeSpan SessionDuration { get; set; }

        [Groups("public")]
        public string GetDisplayBadge() => $"{FullName} ({Role})";
    }

    private sealed class Node
    {
        public string Name { get; set; } = string.Empty;
        public Node? Next { get; set; }
    }

    private sealed class ImmutableRecord(string code, int count = 1)
    {
        public string Code { get; } = code;
        public int Count { get; } = count;
    }

    [DiscriminatorMap("type", ["card", "bank"], [typeof(CreditCardPayment), typeof(BankTransferPayment)])]
    private interface IPaymentMethod
    {
        decimal Amount { get; }
    }

    private sealed class CreditCardPayment : IPaymentMethod
    {
        public decimal Amount { get; set; }
        public string Last4 { get; set; } = string.Empty;
    }

    private sealed class BankTransferPayment : IPaymentMethod
    {
        public decimal Amount { get; set; }
        public string Iban { get; set; } = string.Empty;
    }

    private sealed class CategoryNode
    {
        public string Title { get; set; } = string.Empty;

        [MaxDepth(1)]
        public CategoryNode? Parent { get; set; }
    }

    private sealed class NestedProfileDto
    {
        public string Username { get; set; } = string.Empty;

        [SerializedPath("[profile][bio]")]
        public string Bio { get; set; } = string.Empty;

        [SerializedPath("[profile][social][github]")]
        public string? GitHubHandle { get; set; }
    }

    private sealed class TaggedCatalog
    {
        public List<string> Tags { get; set; } = [];
    }

    private sealed class NullableMetricsRow
    {
        public string Label { get; set; } = string.Empty;
        public int? Count { get; set; }
        public UserRole? Role { get; set; }
    }

    private sealed class ExtendedScalarHolder
    {
        public BigInteger BigValue { get; set; }
        public Int128 Signed128 { get; set; }
        public UInt128 Unsigned128 { get; set; }
        public Half HalfFloat { get; set; }
        public Version AppVersion { get; set; } = new(1, 0);
    }

    private sealed class CustomMappingLoader : IMappingLoader
    {
        public int LoadCount { get; private set; }

        public ClassMetadata LoadClassMetadata(Type type)
        {
            LoadCount++;
            return new AttributeLoader().LoadClassMetadata(type);
        }
    }

    #endregion

    [Fact]
    public void Serialize_WithGroups_FiltersPropertiesMethodsIgnoresAndAppliesSerializedName()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        var user = new UserDto
        {
            Id = 42,
            FullName = "Ada Lovelace",
            Email = "ada@example.com",
            PasswordHash = "hashed_pw",
            Role = UserRole.Admin,
            BirthDate = new DateOnly(1815, 12, 10),
            SessionDuration = TimeSpan.FromMinutes(90)
        };

        var publicContext = new SerializationContext().WithGroups("public");
        var publicJson = serializer.Serialize(user, JsonEncoder.Format, publicContext);

        Assert.Contains("\"id\":42", publicJson);
        Assert.Contains("\"full_name\":\"Ada Lovelace\"", publicJson);
        Assert.Contains("\"role\":\"Admin\"", publicJson);
        Assert.Contains("\"displayBadge\":\"Ada Lovelace (Admin)\"", publicJson);
        Assert.DoesNotContain("ada@example.com", publicJson);
        Assert.DoesNotContain("hashed_pw", publicJson);
    }

    [Fact]
    public void Deserialize_JsonRoundTrip_PopulatesTypesEnumsDatesAndConstructorArgs()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        const string json = """
        {
            "id": 7,
            "full_name": "Grace Hopper",
            "email": "grace@navy.mil",
            "role": "Admin",
            "birthDate": "1906-12-09",
            "sessionDuration": "PT2H15M"
        }
        """;

        var user = serializer.Deserialize<UserDto>(json, JsonEncoder.Format);

        Assert.NotNull(user);
        Assert.Equal(7, user!.Id);
        Assert.Equal("Grace Hopper", user.FullName);
        Assert.Equal("grace@navy.mil", user.Email);
        Assert.Equal(UserRole.Admin, user.Role);
        Assert.Equal(new DateOnly(1906, 12, 9), user.BirthDate);
        Assert.Equal(new TimeSpan(2, 15, 0), user.SessionDuration);

        var immutable = serializer.Deserialize<ImmutableRecord>("""{"code":"ABC"}""", JsonEncoder.Format);
        Assert.NotNull(immutable);
        Assert.Equal("ABC", immutable!.Code);
        Assert.Equal(1, immutable.Count);
    }

    [Fact]
    public void PolymorphicDiscriminatorMap_SerializesAndDeserializesConcreteSubtypes()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        IPaymentMethod payment = new CreditCardPayment { Amount = 99.50m, Last4 = "4242" };

        var json = serializer.Serialize(payment, JsonEncoder.Format);
        Assert.Contains("\"type\":\"card\"", json);
        Assert.Contains("\"last4\":\"4242\"", json);

        var restored = serializer.Deserialize<IPaymentMethod>(json, JsonEncoder.Format);
        var card = Assert.IsType<CreditCardPayment>(restored);
        Assert.Equal(99.50m, card.Amount);
        Assert.Equal("4242", card.Last4);
    }

    [Fact]
    public void CircularReference_ThrowsOrUsesCustomHandler()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        var a = new Node { Name = "A" };
        var b = new Node { Name = "B", Next = a };
        a.Next = b;

        Assert.Throws<CircularReferenceException>(() => serializer.Serialize(a, JsonEncoder.Format));

        var context = new SerializationContext
        {
            CircularReferenceHandler = (obj, _, _) => $"[ref:{((Node)obj).Name}]"
        };

        var json = serializer.Serialize(a, JsonEncoder.Format, context);
        Assert.Contains("\"[ref:A]\"", json);
    }

    [Fact]
    public void MaxDepth_StopsTraversalWhenEnableMaxDepthIsTrue()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        var tree = new CategoryNode
        {
            Title = "Leaf",
            Parent = new CategoryNode
            {
                Title = "Parent",
                Parent = new CategoryNode { Title = "GrandParent" }
            }
        };

        var context = new SerializationContext { EnableMaxDepth = true };
        var json = serializer.Serialize(tree, JsonEncoder.Format, context);

        Assert.Contains("\"title\":\"Leaf\"", json);
        Assert.Contains("\"title\":\"Parent\"", json);
        Assert.DoesNotContain("GrandParent", json);
    }

    [Fact]
    public void NameConverters_CamelCaseAndSnakeCase_ConvertProperly()
    {
        var snake = new CamelCaseToSnakeCaseNameConverter();
        Assert.Equal("first_name", snake.Normalize("FirstName"));
        Assert.Equal("url_path", snake.Normalize("URLPath"));
        Assert.Equal("FirstName", snake.Denormalize("first_name"));

        var camel = new CamelCaseNameConverter();
        Assert.Equal("id", camel.Normalize("ID"));
        Assert.Equal("urlPath", camel.Normalize("URLPath"));
    }

    [Fact]
    public void XmlAndCsvEncoders_EncodeAndDecodeStructuredPayloads()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        var records = new[]
        {
            new { Id = 1, Name = "Alpha, Inc." },
            new { Id = 2, Name = "Beta \"Quoted\"" }
        };

        var csv = serializer.Serialize(records, CsvEncoder.Format);
        Assert.DoesNotContain("\r\n", csv);
        var decodedCsv = serializer.Decode(csv, CsvEncoder.Format) as List<Dictionary<string, object?>>;
        Assert.NotNull(decodedCsv);
        Assert.Equal(2, decodedCsv!.Count);
        Assert.Equal("Alpha, Inc.", decodedCsv[0]["name"]);
        Assert.Equal("Beta \"Quoted\"", decodedCsv[1]["name"]);

        var xmlContext = new SerializationContext().Set(XmlEncoder.RootNodeNameKey, "company");
        var xml = serializer.Serialize(records[0], XmlEncoder.Format, xmlContext);
        Assert.Contains("<company>", xml);
        Assert.Contains("<name>Alpha, Inc.</name>", xml);

        var decodedXml = serializer.Decode(xml, XmlEncoder.Format) as Dictionary<string, object?>;
        Assert.NotNull(decodedXml);
        Assert.Equal("Alpha, Inc.", decodedXml!["name"]);
    }

    [Fact]
    public void ExtraAttributes_ThrowsWhenAllowExtraAttributesIsFalse()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        var strictContext = new SerializationContext { AllowExtraAttributes = false };

        Assert.Throws<ExtraAttributesException>(() =>
            serializer.Deserialize<ImmutableRecord>("""{"code":"X","unknownField":123}""", JsonEncoder.Format, strictContext));
    }

    [Fact]
    public void SerializedPath_FlattensAndRestoresNestedJsonStructures()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        var dto = new NestedProfileDto
        {
            Username = "ada",
            Bio = "Mathematician",
            GitHubHandle = "adalovelace"
        };

        var json = serializer.Serialize(dto, JsonEncoder.Format);
        Assert.Contains("\"profile\":{", json);
        Assert.Contains("\"bio\":\"Mathematician\"", json);
        Assert.Contains("\"social\":{\"github\":\"adalovelace\"}", json);

        var restored = serializer.Deserialize<NestedProfileDto>(json, JsonEncoder.Format,
            new SerializationContext { AllowExtraAttributes = false });
        Assert.NotNull(restored);
        Assert.Equal("ada", restored!.Username);
        Assert.Equal("Mathematician", restored.Bio);
        Assert.Equal("adalovelace", restored.GitHubHandle);
    }

    [Fact]
    public void SerializeEnumsAsIntegers_ContextFlagSerializesEnumUnderlyingValue()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        var user = new UserDto { Id = 1, FullName = "Alan", Role = UserRole.Admin };

        var json = serializer.Serialize(user, JsonEncoder.Format,
            new SerializationContext { SerializeEnumsAsIntegers = true }.WithGroups("public"));

        Assert.Contains("\"role\":2", json);
    }

    [Fact]
    public void PartialDenormalization_CollectsAttributeErrorsAndExtendsSerializationException()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        const string json = """
        {
            "id": 9,
            "full_name": "Katherine Johnson",
            "role": "NotARole",
            "birthDate": "invalid-date"
        }
        """;

        var ex = Assert.Throws<PartialDenormalizationException>(() =>
            serializer.Deserialize<UserDto>(json, JsonEncoder.Format,
                new SerializationContext { CollectDenormalizationErrors = true }));

        Assert.IsAssignableFrom<SerializationException>(ex);
        Assert.Equal(2, ex.Errors.Count);
        var partial = Assert.IsType<UserDto>(ex.Data);
        Assert.Equal(9, partial.Id);
        Assert.Equal("Katherine Johnson", partial.FullName);
    }

    [Fact]
    public void DefaultConstructorArguments_SuppliesFallbackConstructorValues()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        var context = new SerializationContext
        {
            DefaultConstructorArguments = new Dictionary<Type, IReadOnlyDictionary<string, object?>>
            {
                [typeof(ImmutableRecord)] = new Dictionary<string, object?> { ["code"] = "DEFAULT-CODE" }
            }
        };

        var record = serializer.Deserialize<ImmutableRecord>("""{"count":5}""", JsonEncoder.Format, context);
        Assert.NotNull(record);
        Assert.Equal("DEFAULT-CODE", record!.Code);
        Assert.Equal(5, record.Count);
    }

    [Fact]
    public void XmlEncoder_RejectsDtdPayloadsAndWrapsSingleCollectionElements()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();

        const string xxePayload = """
        <?xml version="1.0"?>
        <!DOCTYPE foo [<!ENTITY xxe "pwned">]>
        <response><name>&xxe;</name></response>
        """;
        Assert.Throws<NotEncodableValueException>(() => serializer.Decode(xxePayload, XmlEncoder.Format));

        const string singleTagXml = "<catalog><tags>dotnet</tags></catalog>";
        var catalog = serializer.Deserialize<TaggedCatalog>(singleTagXml, XmlEncoder.Format);
        Assert.NotNull(catalog);
        Assert.Single(catalog!.Tags);
        Assert.Equal("dotnet", catalog.Tags[0]);
    }

    [Fact]
    public void CsvEncoder_TreatsEmptyCellsAsNullForNullableValueTypes()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        const string csv = "label,count,role\nfirst,,\nsecond,42,Admin\n";

        var rows = serializer.Deserialize<List<NullableMetricsRow>>(csv, CsvEncoder.Format);
        Assert.NotNull(rows);
        Assert.Equal(2, rows!.Count);
        Assert.Null(rows[0].Count);
        Assert.Null(rows[0].Role);
        Assert.Equal(42, rows[1].Count);
        Assert.Equal(UserRole.Admin, rows[1].Role);
    }

    [Fact]
    public void ScalarNormalizer_SupportsExtendedNumericAndVersionTypesByDefault()
    {
        var serializer = new Orchestra.Component.Serializer.Serializer();
        var payload = new ExtendedScalarHolder
        {
            BigValue = BigInteger.Parse("123456789012345678901234567890"),
            Signed128 = Int128.MaxValue,
            Unsigned128 = UInt128.MaxValue,
            HalfFloat = (Half)3.5f,
            AppVersion = new Version(1, 4, 0)
        };

        var json = serializer.Serialize(payload, JsonEncoder.Format);
        var restored = serializer.Deserialize<ExtendedScalarHolder>(json, JsonEncoder.Format);

        Assert.NotNull(restored);
        Assert.Equal(payload.BigValue, restored!.BigValue);
        Assert.Equal(payload.Signed128, restored.Signed128);
        Assert.Equal(payload.Unsigned128, restored.Unsigned128);
        Assert.Equal(payload.HalfFloat, restored.HalfFloat);
        Assert.Equal(payload.AppVersion, restored.AppVersion);
    }

    [Fact]
    public void ClassMetadataFactory_DelegatesToMappingLoaderAndCachesResults()
    {
        var loader = new CustomMappingLoader();
        var factory = new ClassMetadataFactory(loader);

        var first = factory.GetMetadataFor(typeof(UserDto));
        var second = factory.GetMetadataFor(typeof(UserDto));

        Assert.Same(first, second);
        Assert.Equal(1, loader.LoadCount);
    }
}
