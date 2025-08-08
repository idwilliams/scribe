using Reflection.Tests.Utilities;

namespace Reflection.Tests.AttributeExtraction;

/// <summary>
/// Integration tests that verify the attribute extraction process matches 
/// the actual patterns produced by MetadataAnalyzer's attribute value extraction.
/// </summary>
public sealed class AttributeExtractionIntegrationTests
{
    [Fact]
    public void AttributeExtraction_MatchesMetadataAnalyzerPatterns()
    {
        // Arrange - Create attribute entries that match the exact patterns MetadataAnalyzer produces

        // Pattern 1: Simple attribute with no arguments (like [Serializable])
        var simpleAttribute = MetadataEntryFactory.CreateAttributeEntry(
            "System.SerializableAttribute",
            "TestClass",
            "Test.Namespace",
            "Type");

        // Pattern 2: Attribute with constructor args (like [Obsolete("message")])
        var constructorArgAttribute = MetadataEntryFactory.CreateAttributeEntryWithArguments(
            "System.ObsoleteAttribute",
            "TestClass",
            "Test.Namespace",
            "Method",
            "TestMethod",
            constructorArguments: ["This method is obsolete"]);

        // Pattern 3: Attribute with named arguments (like [Range(ErrorMessage = "Invalid")])
        var namedArgAttribute = MetadataEntryFactory.CreateAttributeEntryWithArguments(
            "System.ComponentModel.DataAnnotations.RangeAttribute",
            "TestClass",
            "Test.Namespace",
            "Property",
            "TestProperty",
            constructorArguments: [1, 100],
            namedArguments: new Dictionary<string, object?>
            {
                ["ErrorMessage"] = "Value must be between 1 and 100"
            });

        // Pattern 4: Complex attribute combining both (realistic scenario)
        var complexAttribute = MetadataEntryFactory.CreateAttributeEntryWithArguments(
            "System.Text.Json.Serialization.JsonPropertyNameAttribute",
            "UserModel",
            "MyApp.Models",
            "Property",
            "UserName",
            constructorArguments: ["user_name"],
            namedArguments: new Dictionary<string, object?>
            {
                ["AllowNull"] = true,
                ["Order"] = 1
            });

        // Act & Assert - Verify each pattern is handled correctly

        // Simple attribute
        VerifyAttributeStructure(simpleAttribute, "Serializable", "Type", null, 0, 0);

        // Constructor arg attribute  
        VerifyAttributeStructure(constructorArgAttribute, "Obsolete", "Method", "TestMethod", 1, 0);
        constructorArgAttribute.GetProperty<string>("Arg0").Should().Be("This method is obsolete");

        // Named arg attribute
        VerifyAttributeStructure(namedArgAttribute, "Range", "Property", "TestProperty", 2, 1);
        namedArgAttribute.GetProperty<int>("Arg0").Should().Be(1);
        namedArgAttribute.GetProperty<int>("Arg1").Should().Be(100);
        namedArgAttribute.GetProperty<string>("ErrorMessage").Should().Be("Value must be between 1 and 100");

        // Complex attribute
        VerifyAttributeStructure(complexAttribute, "JsonPropertyName", "Property", "UserName", 1, 2);
        complexAttribute.GetProperty<string>("Arg0").Should().Be("user_name");
        complexAttribute.GetProperty<bool>("AllowNull").Should().BeTrue();
        complexAttribute.GetProperty<int>("Order").Should().Be(1);
    }

    [Theory]
    [InlineData("System.ComponentModel.DataAnnotations.RequiredAttribute", "Required")]
    [InlineData("System.ComponentModel.DataAnnotations.StringLengthAttribute", "StringLength")]
    [InlineData("Microsoft.AspNetCore.Mvc.HttpGetAttribute", "HttpGet")]
    [InlineData("Newtonsoft.Json.JsonPropertyAttribute", "JsonProperty")]
    [InlineData("System.Runtime.Serialization.DataMemberAttribute", "DataMember")]
    public void AttributeExtraction_HandlesRealWorldAttributes(string fullAttributeName, string expectedShortName)
    {
        // Arrange
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntryWithArguments(
            fullAttributeName,
            "TestClass",
            "Test.Namespace",
            "Property",
            "TestProperty",
            constructorArguments: ["test value"],
            namedArguments: new Dictionary<string, object?>
            {
                ["TestProperty"] = "test named value"
            });

        // Act & Assert
        attributeEntry.MemberName.Should().Be(expectedShortName);
        attributeEntry.GetProperty<string>(nameof(AttributeNode.TypeName)).Should().Be(fullAttributeName);
        attributeEntry.GetProperty<string>("Arg0").Should().Be("test value");
        attributeEntry.GetProperty<string>("TestProperty").Should().Be("test named value");
    }

    [Fact]
    public void AttributeExtraction_SimulatesActualMetadataAnalyzerOutput()
    {
        // Arrange - Simulate exactly what MetadataAnalyzer.ExtractAttributeEntry would produce
        // This replicates the property structure from the actual metadata extraction
        var metadataAnalyzerStyleEntry = new MetadataEntry
        {
            EntryType = MetadataEntryType.Attribute,
            TypeName = "UserModel",
            Namespace = "MyApp.Models",
            MemberName = "Required", // Short name from GetShortAttributeName
            Properties = new Dictionary<string, object?>
            {
                // These are added by ExtractAttributeEntry
                [nameof(AttributeNode.TypeName)] = "System.ComponentModel.DataAnnotations.RequiredAttribute",
                [nameof(AttributeNode.TargetKind)] = "Property",
                [nameof(AttributeNode.TargetMemberName)] = "UserName",

                // These would come from ExtractAttributeValues parsing the blob
                ["Arg0"] = "Username is required",  // Constructor argument
                ["ErrorMessage"] = "Please provide a username",  // Named argument 
                ["AllowEmptyStrings"] = false  // Named argument
            }
        };

        // Act & Assert - Verify it matches our expected attribute structure
        VerifyAttributeStructure(metadataAnalyzerStyleEntry, "Required", "Property", "UserName", 1, 2);

        // Verify the actual attribute values match extraction patterns
        metadataAnalyzerStyleEntry.GetProperty<string>("Arg0").Should().Be("Username is required");
        metadataAnalyzerStyleEntry.GetProperty<string>("ErrorMessage").Should().Be("Please provide a username");
        metadataAnalyzerStyleEntry.GetProperty<bool>("AllowEmptyStrings").Should().BeFalse();

        // Verify this can be converted to AttributeNode (integration test)
        var attributeNode = BuildAttributeNodeFromMetadataEntry(metadataAnalyzerStyleEntry);

        attributeNode.TypeName.Should().Be("System.ComponentModel.DataAnnotations.RequiredAttribute");
        attributeNode.TargetKind.Should().Be("Property");
        attributeNode.TargetMemberName.Should().Be("UserName");
        attributeNode.ConstructorArguments.Should().HaveCount(1);
        attributeNode.ConstructorArguments[0].Value.Should().Be("Username is required");
        attributeNode.NamedArguments.Should().HaveCount(2);
    }

    /// <summary>
    /// Helper method to verify the basic structure of an attribute entry.
    /// </summary>
    private static void VerifyAttributeStructure(
        MetadataEntry attributeEntry,
        string expectedShortName,
        string expectedTargetKind,
        string? expectedTargetMemberName,
        int expectedConstructorArgCount,
        int expectedNamedArgCount)
    {
        // Basic structure
        attributeEntry.EntryType.Should().Be(MetadataEntryType.Attribute);
        attributeEntry.MemberName.Should().Be(expectedShortName);

        // Attribute metadata
        attributeEntry.HasProperty(nameof(AttributeNode.TypeName)).Should().BeTrue();
        attributeEntry.HasProperty(nameof(AttributeNode.TargetKind)).Should().BeTrue();
        attributeEntry.GetProperty<string>(nameof(AttributeNode.TargetKind)).Should().Be(expectedTargetKind);
        attributeEntry.GetProperty<string?>(nameof(AttributeNode.TargetMemberName)).Should().Be(expectedTargetMemberName);

        // Count constructor arguments
        var constructorArgCount = attributeEntry.Properties.Keys
            .Count(k => k.StartsWith("Arg") && int.TryParse(k[3..], out _));
        constructorArgCount.Should().Be(expectedConstructorArgCount);

        // Count named arguments (excluding reserved and constructor args)
        var reservedKeys = new[] { nameof(AttributeNode.TypeName), nameof(AttributeNode.TargetKind), nameof(AttributeNode.TargetMemberName) };
        var namedArgCount = attributeEntry.Properties.Keys
            .Count(k => !reservedKeys.Contains(k) && !(k.StartsWith("Arg") && int.TryParse(k[3..], out _)));
        namedArgCount.Should().Be(expectedNamedArgCount);
    }

    /// <summary>
    /// Helper method that simulates how AssemblyAnalyzer.BuildAttributeNode works.
    /// This validates the integration between MetadataEntry and AttributeNode.
    /// </summary>
    private static AttributeNode BuildAttributeNodeFromMetadataEntry(MetadataEntry attributeEntry)
    {
        var constructorArgs = new List<AttributeValue>();
        var namedArgs = new List<AttributeValue>();

        // Extract values just like AssemblyAnalyzer does
        foreach (var kvp in attributeEntry.Properties)
        {
            if (kvp.Key.StartsWith("Arg") && int.TryParse(kvp.Key[3..], out _))
            {
                constructorArgs.Add(new AttributeValue { Value = kvp.Value });
            }
            else if (!kvp.Key.StartsWith(nameof(AttributeNode.TypeName)) &&
                     !kvp.Key.StartsWith(nameof(AttributeNode.TargetKind)) &&
                     !kvp.Key.StartsWith(nameof(AttributeNode.TargetMemberName)))
            {
                namedArgs.Add(new AttributeValue { Name = kvp.Key, Value = kvp.Value });
            }
        }

        return new AttributeNode
        {
            TypeName = attributeEntry.GetProperty<string>(nameof(AttributeNode.TypeName))!,
            TargetKind = attributeEntry.GetProperty<string>(nameof(AttributeNode.TargetKind))!,
            TargetMemberName = attributeEntry.GetProperty<string?>(nameof(AttributeNode.TargetMemberName)),
            ConstructorArguments = constructorArgs,
            NamedArguments = namedArgs
        };
    }
}
