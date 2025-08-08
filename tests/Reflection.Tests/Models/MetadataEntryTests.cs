namespace Reflection.Tests.Models;

/// <summary>
/// Tests for the MetadataEntry record.
/// </summary>
public sealed class MetadataEntryTests
{
    [Fact]
    public void Constructor_WithValidData_SetsAllProperties()
    {
        // Arrange
        var entryType = MetadataEntryType.Type;
        var nameSpace = "Test.Namespace";
        var typeName = "TestType";
        var memberName = "TestMember";
        var properties = new Dictionary<string, object?> { ["Key"] = "Value" };

        // Act
        var entry = new MetadataEntry
        {
            EntryType = entryType,
            Namespace = nameSpace,
            TypeName = typeName,
            MemberName = memberName,
            Properties = properties
        };

        // Assert
        entry.EntryType.Should().Be(entryType);
        entry.Namespace.Should().Be(nameSpace);
        entry.TypeName.Should().Be(typeName);
        entry.MemberName.Should().Be(memberName);
        entry.Properties.Should().BeEquivalentTo(properties);
    }

    [Fact]
    public void FullTypeName_ReturnsCorrectFormat()
    {
        // Arrange
        var entry = new MetadataEntry
        {
            EntryType = MetadataEntryType.Type,
            Namespace = "Test.Namespace",
            TypeName = "TestType",
            Properties = []
        };

        // Act
        var fullTypeName = entry.FullTypeName;

        // Assert
        fullTypeName.Should().Be("Test.Namespace.TestType");
    }

    [Fact]
    public void FullTypeName_WithEmptyNamespace_ReturnsTypeNameOnly()
    {
        // Arrange
        var entry = new MetadataEntry
        {
            EntryType = MetadataEntryType.Type,
            Namespace = "",
            TypeName = "TestType",
            Properties = []
        };

        // Act
        var fullTypeName = entry.FullTypeName;

        // Assert
        fullTypeName.Should().Be("TestType");
    }

    [Theory]
    [InlineData("ExistingKey", true)]
    [InlineData("NonExistentKey", false)]
    public void HasProperty_ReturnsCorrectResult(string key, bool expectedResult)
    {
        // Arrange
        var entry = new MetadataEntry
        {
            EntryType = MetadataEntryType.Type,
            Namespace = "Test",
            TypeName = "Type",
            Properties = new Dictionary<string, object?> { ["ExistingKey"] = "ExpectedValue" }
        };

        // Act
        var result = entry.HasProperty(key);

        // Assert
        result.Should().Be(expectedResult);
    }

    [Theory]
    [InlineData("StringKey", "StringValue")]
    [InlineData("IntKey", 42)]
    [InlineData("BoolKey", true)]
    [InlineData("NullKey", null)]
    public void GetProperty_WithExistingKey_ReturnsCorrectValue(string key, object? expectedValue)
    {
        // Arrange
        var entry = new MetadataEntry
        {
            EntryType = MetadataEntryType.Type,
            Namespace = "Test",
            TypeName = "Type",
            Properties = new Dictionary<string, object?> { [key] = expectedValue }
        };

        // Act
        var result = entry.GetProperty<object?>(key);

        // Assert
        result.Should().Be(expectedValue);
    }

    [Fact]
    public void GetProperty_WithNonExistentKey_ReturnsDefault()
    {
        // Arrange
        var entry = new MetadataEntry
        {
            EntryType = MetadataEntryType.Type,
            Namespace = "Test",
            TypeName = "Type",
            Properties = []
        };

        // Act
        var result = entry.GetProperty<string>("NonExistentKey");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetProperty_WithWrongType_ReturnsDefault()
    {
        // Arrange
        var entry = new MetadataEntry
        {
            EntryType = MetadataEntryType.Type,
            Namespace = "Test",
            TypeName = "Type",
            Properties = new Dictionary<string, object?> { ["Key"] = "StringValue" }
        };

        // Act
        var result = entry.GetProperty<int>("Key");

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public void Equality_WithSameValues_ReturnsTrue()
    {
        // Arrange
        var properties = new Dictionary<string, object?> { ["Key"] = "Value" };
        var entry1 = new MetadataEntry
        {
            EntryType = MetadataEntryType.Type,
            Namespace = "Test",
            TypeName = "Type",
            MemberName = "Member",
            Properties = properties
        };
        var entry2 = new MetadataEntry
        {
            EntryType = MetadataEntryType.Type,
            Namespace = "Test",
            TypeName = "Type",
            MemberName = "Member",
            Properties = properties
        };

        // Act & Assert
        entry1.Should().Be(entry2);
        (entry1 == entry2).Should().BeTrue();
        entry1.GetHashCode().Should().Be(entry2.GetHashCode());
    }

    [Fact]
    public void Equality_WithDifferentValues_ReturnsFalse()
    {
        // Arrange
        var entry1 = new MetadataEntry
        {
            EntryType = MetadataEntryType.Type,
            Namespace = "Test1",
            TypeName = "Type",
            Properties = []
        };
        var entry2 = new MetadataEntry
        {
            EntryType = MetadataEntryType.Type,
            Namespace = "Test2",
            TypeName = "Type",
            Properties = []
        };

        // Act & Assert
        entry1.Should().NotBe(entry2);
        (entry1 != entry2).Should().BeTrue();
    }

    [Fact]
    public void GetProperty_WithValidProperty_ReturnsTypedValue()
    {
        // Arrange
        var entry = new MetadataEntry
        {
            EntryType = MetadataEntryType.Property,
            Namespace = "Test",
            TypeName = "TestClass",
            Properties = new Dictionary<string, object?>
            {
                { "IsStatic", true },
                { "Accessibility", "Public" },
                { "LineNumber", 42 },
                { "NullValue", null },
                { "DecimalValue", 3.14m },
            }
        };

        // Act & Assert
        entry.GetProperty<bool>("IsStatic").Should().Be(true);
        entry.GetProperty<string>("Accessibility").Should().Be("Public");
        entry.GetProperty<int>("LineNumber").Should().Be(42);
        entry.GetProperty<decimal>("DecimalValue").Should().Be(3.14m);
        entry.GetProperty<string>("NullValue").Should().BeNull();
        entry.GetProperty<string>("NonExistent").Should().BeNull();
        entry.GetProperty<int>("NonExistent").Should().Be(0);
        entry.GetProperty<string>("IsStatic").Should().BeNull(); // Wrong type conversion
    }

    [Fact]
    public void HasProperty_ChecksPropertyExistence()
    {
        // Arrange
        var entry = new MetadataEntry
        {
            EntryType = MetadataEntryType.Method,
            Namespace = "Test",
            TypeName = "TestClass",
            Properties = new Dictionary<string, object?>
            {
                { "IsStatic", true },
                { "NullValue", null },
                { "EmptyString", "" },
            }
        };

        // Act & Assert
        entry.HasProperty("IsStatic").Should().BeTrue();
        entry.HasProperty("NullValue").Should().BeTrue();
        entry.HasProperty("EmptyString").Should().BeTrue();
        entry.HasProperty("NonExistent").Should().BeFalse();
        entry.HasProperty("").Should().BeFalse();
    }

    [Fact]
    public void CreateTypeEntry_CreatesCorrectEntry()
    {
        // Arrange
        var properties = new Dictionary<string, object?>
        {
            { "IsPublic", true },
            { "IsSealed", false },
            { "BaseType", "System.Object" }
        };

        // Act
        var entry = MetadataEntry.CreateTypeEntry("Person", "MyProject.Models", properties);

        // Assert
        entry.EntryType.Should().Be(MetadataEntryType.Type);
        entry.TypeName.Should().Be("Person");
        entry.Namespace.Should().Be("MyProject.Models");
        entry.MemberName.Should().BeNull();
        entry.Properties.Should().BeEquivalentTo(properties);
        entry.FullTypeName.Should().Be("MyProject.Models.Person");
    }

    [Fact]
    public void CreatePropertyEntry_CreatesCorrectEntry()
    {
        // Arrange
        var properties = new Dictionary<string, object?>
        {
            { "PropertyType", "string" },
            { "CanRead", true },
            { "CanWrite", true }
        };

        // Act
        var entry = MetadataEntry.CreatePropertyEntry("Name", "Person", "MyProject.Models", properties);

        // Assert
        entry.EntryType.Should().Be(MetadataEntryType.Property);
        entry.MemberName.Should().Be("Name");
        entry.TypeName.Should().Be("Person");
        entry.Namespace.Should().Be("MyProject.Models");
        entry.Properties.Should().BeEquivalentTo(properties);
    }

    [Fact]
    public void CreateMethodEntry_CreatesCorrectEntry()
    {
        // Arrange
        var properties = new Dictionary<string, object?>
        {
            { "ReturnType", "void" },
            { "IsStatic", false },
            { "ParameterCount", 2 }
        };

        // Act
        var entry = MetadataEntry.CreateMethodEntry("GetFullName", "Person", "MyProject.Models", properties);

        // Assert
        entry.EntryType.Should().Be(MetadataEntryType.Method);
        entry.MemberName.Should().Be("GetFullName");
        entry.TypeName.Should().Be("Person");
        entry.Namespace.Should().Be("MyProject.Models");
        entry.Properties.Should().BeEquivalentTo(properties);
    }

    [Fact]
    public void CreateAttributeEntry_CreatesCorrectEntry()
    {
        // Arrange
        var properties = new Dictionary<string, object?>
        {
            { "AttributeType", "System.ComponentModel.DataAnnotations.RequiredAttribute" },
            { "TargetKind", "Property" },
            { "ErrorMessage", "This field is required" }
        };

        // Act
        var entry = MetadataEntry.CreateAttributeEntry("Required", "Person", "MyProject.Models", properties);

        // Assert
        entry.EntryType.Should().Be(MetadataEntryType.Attribute);
        entry.MemberName.Should().Be("Required");
        entry.TypeName.Should().Be("Person");
        entry.Namespace.Should().Be("MyProject.Models");
        entry.Properties.Should().BeEquivalentTo(properties);
    }

    [Fact]
    public void ComplexProperties_HandledCorrectly()
    {
        // Arrange
        var complexProperties = new Dictionary<string, object?>
        {
            { "StringArray", new[] { "one", "two", "three" } },
            { "NestedDictionary", new Dictionary<string, int> { { "a", 1 }, { "b", 2 } } },
            { "TypeObject", typeof(string) },
            { "DateTime", new DateTime(2023, 1, 1) },
            { "Enum", ConsoleColor.Red },
        };

        var entry = new MetadataEntry
        {
            EntryType = MetadataEntryType.Type,
            Namespace = "Test",
            TypeName = "ComplexClass",
            Properties = complexProperties
        };

        // Act & Assert
        entry.GetProperty<string[]>("StringArray").Should().BeEquivalentTo(new[] { "one", "two", "three" });
        entry.GetProperty<Dictionary<string, int>>("NestedDictionary").Should().ContainKeys("a", "b");
        entry.GetProperty<Type>("TypeObject").Should().Be(typeof(string));
        entry.GetProperty<DateTime>("DateTime").Should().Be(new DateTime(2023, 1, 1));
        entry.GetProperty<ConsoleColor>("Enum").Should().Be(ConsoleColor.Red);
    }
}
