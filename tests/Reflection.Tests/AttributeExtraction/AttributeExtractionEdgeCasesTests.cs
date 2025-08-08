using Reflection.Tests.Utilities;

namespace Reflection.Tests.AttributeExtraction;

/// <summary>
/// Tests for edge cases and error scenarios in attribute property extraction.
/// Focuses on the low-level blob parsing and attribute value extraction robustness.
/// </summary>
public sealed class AttributeExtractionEdgeCasesTests
{
    [Fact]
    public void AttributeEntry_WithInvalidArgumentIndex_DoesNotBreakExtraction()
    {
        // Arrange - Simulating malformed attribute data with non-sequential argument indices
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "TestAttribute",
            "TestClass",
            "Test.Namespace",
            "Type",
            null,
            new Dictionary<string, object?>
            {
                ["Arg0"] = "first",
                ["Arg2"] = "third",  // Missing Arg1
                ["Arg5"] = "sixth",  // Gap in sequence
                ["NotAnArg"] = "not an argument"
            });

        // Act & Assert - Should handle gaps gracefully
        attributeEntry.HasProperty("Arg0").Should().BeTrue();
        attributeEntry.GetProperty<string>("Arg0").Should().Be("first");

        attributeEntry.HasProperty("Arg1").Should().BeFalse();

        attributeEntry.HasProperty("Arg2").Should().BeTrue();
        attributeEntry.GetProperty<string>("Arg2").Should().Be("third");

        attributeEntry.HasProperty("Arg5").Should().BeTrue();
        attributeEntry.GetProperty<string>("Arg5").Should().Be("sixth");

        attributeEntry.HasProperty("NotAnArg").Should().BeTrue();
        attributeEntry.GetProperty<string>("NotAnArg").Should().Be("not an argument");
    }

    [Fact]
    public void AttributeEntry_WithMalformedArgumentKeys_HandlesGracefully()
    {
        // Arrange - Testing various malformed argument key patterns
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "TestAttribute",
            "TestClass",
            "Test.Namespace",
            "Type",
            null,
            new Dictionary<string, object?>
            {
                ["Arg"] = "incomplete key",           // No number
                ["Arg-1"] = "negative index",         // Negative
                ["ArgABC"] = "non-numeric",          // Non-numeric suffix
                ["ARG0"] = "wrong case",             // Wrong case
                ["arg0"] = "lowercase",              // Lowercase
                ["Arg0x"] = "suffix after number",   // Extra characters
                ["Arg999"] = "large index"           // Very large index
            });

        // Act & Assert - Should preserve all values as-is since they're not valid Arg patterns
        attributeEntry.GetProperty<string>("Arg").Should().Be("incomplete key");
        attributeEntry.GetProperty<string>("Arg-1").Should().Be("negative index");
        attributeEntry.GetProperty<string>("ArgABC").Should().Be("non-numeric");
        attributeEntry.GetProperty<string>("ARG0").Should().Be("wrong case");
        attributeEntry.GetProperty<string>("arg0").Should().Be("lowercase");
        attributeEntry.GetProperty<string>("Arg0x").Should().Be("suffix after number");
        attributeEntry.GetProperty<string>("Arg999").Should().Be("large index");
    }

    [Fact]
    public void AttributeEntry_WithNullAndEmptyValues_PreservesAllValueStates()
    {
        // Arrange - Testing various null/empty states in attribute values
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "TestAttribute",
            "TestClass",
            "Test.Namespace",
            "Property",
            "TestProperty",
            new Dictionary<string, object?>
            {
                ["Arg0"] = null,
                ["Arg1"] = "",
                ["Arg2"] = default(object),
                ["Arg3"] = DBNull.Value,

                ["NullProperty"] = null,
                ["EmptyProperty"] = "",
                ["DefaultProperty"] = default(object),
                ["DBNullProperty"] = DBNull.Value
            });

        // Act & Assert - All value states should be preserved exactly
        attributeEntry.HasProperty("Arg0").Should().BeTrue();
        attributeEntry.GetProperty<object?>("Arg0").Should().BeNull();

        attributeEntry.HasProperty("Arg1").Should().BeTrue();
        attributeEntry.GetProperty<string>("Arg1").Should().Be("");

        attributeEntry.HasProperty("Arg2").Should().BeTrue();
        attributeEntry.GetProperty<object?>("Arg2").Should().BeNull();

        attributeEntry.HasProperty("Arg3").Should().BeTrue();
        attributeEntry.GetProperty<object>("Arg3").Should().Be(DBNull.Value);

        // Named properties should behave the same way
        attributeEntry.GetProperty<object?>("NullProperty").Should().BeNull();
        attributeEntry.GetProperty<string>("EmptyProperty").Should().Be("");
        attributeEntry.GetProperty<object?>("DefaultProperty").Should().BeNull();
        attributeEntry.GetProperty<object>("DBNullProperty").Should().Be(DBNull.Value);
    }

    [Fact]
    public void AttributeEntry_WithComplexObjectValues_HandlesComplexTypes()
    {
        // Arrange - Testing attribute values that are complex objects or types
        var complexObject = new { Name = "Test", Value = 42 };
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "TestAttribute",
            "TestClass",
            "Test.Namespace",
            "Method",
            "TestMethod",
            new Dictionary<string, object?>
            {
                ["Arg0"] = typeof(string),           // Type object
                ["Arg1"] = complexObject,            // Anonymous object
                ["Arg2"] = new[] { 1, 2, 3 },       // Array
                ["Arg3"] = DateTime.Now,             // DateTime
                ["Arg4"] = Guid.NewGuid(),           // Guid

                ["TypeProperty"] = typeof(int),
                ["ObjectProperty"] = complexObject,
                ["ArrayProperty"] = new[] { "a", "b", "c" },
                ["DateProperty"] = new DateTime(2025, 1, 1),
                ["GuidProperty"] = Guid.Empty
            });

        // Act & Assert - Complex objects should be stored as-is
        attributeEntry.GetProperty<Type>("Arg0").Should().Be(typeof(string));
        attributeEntry.GetProperty<object>("Arg1").Should().Be(complexObject);
        attributeEntry.GetProperty<int[]>("Arg2").Should().BeEquivalentTo(new[] { 1, 2, 3 });
        attributeEntry.GetProperty<DateTime>("Arg3").Should().BeAfter(DateTime.MinValue);
        attributeEntry.GetProperty<Guid>("Arg4").Should().NotBe(Guid.Empty);

        attributeEntry.GetProperty<Type>("TypeProperty").Should().Be(typeof(int));
        attributeEntry.GetProperty<object>("ObjectProperty").Should().Be(complexObject);
        attributeEntry.GetProperty<string[]>("ArrayProperty").Should().BeEquivalentTo(new[] { "a", "b", "c" });
        attributeEntry.GetProperty<DateTime>("DateProperty").Should().Be(new DateTime(2025, 1, 1));
        attributeEntry.GetProperty<Guid>("GuidProperty").Should().Be(Guid.Empty);
    }

    [Fact]
    public void AttributeEntry_WithVeryLargeNumberOfProperties_HandlesHighVolume()
    {
        // Arrange - Testing performance and correctness with many properties
        var properties = new Dictionary<string, object?>();

        // Add many constructor arguments
        for (int i = 0; i < 50; i++)
        {
            properties[$"Arg{i}"] = $"Constructor argument {i}";
        }

        // Add many named properties
        for (int i = 0; i < 100; i++)
        {
            properties[$"Property{i}"] = $"Named property {i}";
        }

        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "TestLargeAttribute",
            "TestClass",
            "Test.Namespace",
            "Type",
            null,
            properties);

        // Act & Assert - All properties should be accessible
        for (int i = 0; i < 50; i++)
        {
            attributeEntry.HasProperty($"Arg{i}").Should().BeTrue();
            attributeEntry.GetProperty<string>($"Arg{i}").Should().Be($"Constructor argument {i}");
        }

        for (int i = 0; i < 100; i++)
        {
            attributeEntry.HasProperty($"Property{i}").Should().BeTrue();
            attributeEntry.GetProperty<string>($"Property{i}").Should().Be($"Named property {i}");
        }

        // Verify total property count (150 + 3 reserved = 153)
        attributeEntry.Properties.Should().HaveCount(153);
    }

    [Fact]
    public void AttributeEntry_WithDuplicatePropertyNames_LastValueWins()
    {
        // Arrange - Testing what happens with duplicate property names (shouldn't happen in real metadata but test robustness)
        var properties = new Dictionary<string, object?>
        {
            ["DuplicateKey"] = "first value"
        };

        // Simulate overwriting (Dictionary behavior)
        properties["DuplicateKey"] = "second value";

        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "TestDuplicateAttribute",
            "TestClass",
            "Test.Namespace",
            "Type",
            null,
            properties);

        // Act & Assert - Should contain the last value
        attributeEntry.HasProperty("DuplicateKey").Should().BeTrue();
        attributeEntry.GetProperty<string>("DuplicateKey").Should().Be("second value");

        // Should only have one instance of the property
        attributeEntry.Properties.Keys.Count(k => k == "DuplicateKey").Should().Be(1);
    }

    [Theory]
    [InlineData("System.ComponentModel.DataAnnotations.RequiredAttribute", "Required")]
    [InlineData("System.ComponentModel.DataAnnotations.StringLengthAttribute", "StringLength")]
    [InlineData("System.ObsoleteAttribute", "Obsolete")]
    [InlineData("TestAttribute", "Test")]
    [InlineData("SomeVeryLongAttributeNameAttribute", "SomeVeryLongAttributeName")]
    [InlineData("NoSuffixAttr", "NoSuffixAttr")]  // No "Attribute" suffix
    [InlineData("AttributeAttribute", "Attribute")]  // Edge case: ends with "Attribute" twice
    public void AttributeEntry_ShortAttributeName_ExtractsCorrectly(string fullName, string expectedShortName)
    {
        // Arrange
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            fullName,
            "TestClass",
            "Test.Namespace",
            "Type");

        // Act & Assert - The MemberName should be the short attribute name
        attributeEntry.MemberName.Should().Be(expectedShortName);
    }

    [Fact]
    public void AttributeEntry_ExtractsAllAttributeDataForComplexScenario()
    {
        // Arrange - Comprehensive test simulating a complex real-world attribute
        // [JsonPropertyName("user_name", AllowNull = true, WriteNullValues = false)]
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "System.Text.Json.Serialization.JsonPropertyNameAttribute",
            "UserModel",
            "MyApp.Models",
            "Property",
            "UserName",
            new Dictionary<string, object?>
            {
                // Constructor argument
                ["Arg0"] = "user_name",

                // Named properties
                ["AllowNull"] = true,
                ["WriteNullValues"] = false,
                ["Order"] = 1,
                ["PropertyName"] = "user_name"  // Sometimes duplicates constructor arg
            });

        // Act & Assert - Verify all aspects of attribute extraction

        // Basic attribute metadata
        attributeEntry.EntryType.Should().Be(MetadataEntryType.Attribute);
        attributeEntry.TypeName.Should().Be("UserModel");
        attributeEntry.Namespace.Should().Be("MyApp.Models");
        attributeEntry.MemberName.Should().Be("JsonPropertyName");

        // Attribute-specific metadata
        attributeEntry.GetProperty<string>(nameof(AttributeNode.TypeName)).Should().Be("System.Text.Json.Serialization.JsonPropertyNameAttribute");
        attributeEntry.GetProperty<string>(nameof(AttributeNode.TargetKind)).Should().Be("Property");
        attributeEntry.GetProperty<string>(nameof(AttributeNode.TargetMemberName)).Should().Be("UserName");

        // Constructor arguments
        attributeEntry.GetProperty<string>("Arg0").Should().Be("user_name");

        // Named arguments with various types
        attributeEntry.GetProperty<bool>("AllowNull").Should().BeTrue();
        attributeEntry.GetProperty<bool>("WriteNullValues").Should().BeFalse();
        attributeEntry.GetProperty<int>("Order").Should().Be(1);
        attributeEntry.GetProperty<string>("PropertyName").Should().Be("user_name");

        // Verify property counts and no unexpected properties
        var expectedPropertyCount =
            3 +  // Required: TypeName, TargetKind, TargetMemberName
            1 +  // Constructor: Arg0
            4;   // Named: AllowNull, WriteNullValues, Order, PropertyName

        attributeEntry.Properties.Should().HaveCount(expectedPropertyCount);
    }
}
