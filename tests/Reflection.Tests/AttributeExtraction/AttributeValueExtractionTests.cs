using Reflection.Tests.Utilities;

namespace Reflection.Tests.AttributeExtraction;

/// <summary>
/// Comprehensive tests for attribute property extraction and all variations of property population.
/// Tests the complex attribute value extraction process that parses constructor args and named args.
/// </summary>
public sealed class AttributeValueExtractionTests
{
    [Fact]
    public void AttributeEntry_WithConstructorArguments_ExtractsArgumentsAsArgProperties()
    {
        // Arrange - Simulating attribute like [Required("Error message")]
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "System.ComponentModel.DataAnnotations.RequiredAttribute",
            "TestClass",
            "Test.Namespace",
            "Property",
            "TestProperty",
            new Dictionary<string, object?>
            {
                ["Arg0"] = "Custom error message",
                ["Arg1"] = 123
            });

        // Act & Assert
        attributeEntry.HasProperty("Arg0").Should().BeTrue();
        attributeEntry.GetProperty<string>("Arg0").Should().Be("Custom error message");
        attributeEntry.HasProperty("Arg1").Should().BeTrue();
        attributeEntry.GetProperty<int>("Arg1").Should().Be(123);
    }

    [Fact]
    public void AttributeEntry_WithNamedArguments_ExtractsNamedPropertiesCorrectly()
    {
        // Arrange - Simulating attribute like [Range(1, 100, ErrorMessage = "Invalid range")]
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "System.ComponentModel.DataAnnotations.RangeAttribute",
            "TestClass",
            "Test.Namespace",
            "Property",
            "TestProperty",
            new Dictionary<string, object?>
            {
                ["Arg0"] = 1,           // Constructor arg: minimum
                ["Arg1"] = 100,         // Constructor arg: maximum
                ["ErrorMessage"] = "Invalid range",      // Named argument
                ["ErrorMessageResourceType"] = typeof(string).FullName, // Named argument
                ["AllowEmptyStrings"] = true            // Named argument
            });

        // Act & Assert - Constructor arguments
        attributeEntry.GetProperty<int>("Arg0").Should().Be(1);
        attributeEntry.GetProperty<int>("Arg1").Should().Be(100);

        // Act & Assert - Named arguments
        attributeEntry.GetProperty<string>("ErrorMessage").Should().Be("Invalid range");
        attributeEntry.GetProperty<string>("ErrorMessageResourceType").Should().Be(typeof(string).FullName);
        attributeEntry.GetProperty<bool>("AllowEmptyStrings").Should().BeTrue();
    }

    [Fact]
    public void AttributeEntry_WithMixedValueTypes_HandlesAllDataTypes()
    {
        // Arrange - Testing various data types that could appear in attributes
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "TestComplexAttribute",
            "TestClass",
            "Test.Namespace",
            "Type",
            null,
            new Dictionary<string, object?>
            {
                // Constructor arguments with different types
                ["Arg0"] = "string value",
                ["Arg1"] = 42,
                ["Arg2"] = true,
                ["Arg3"] = 3.14,
                ["Arg4"] = null,

                // Named arguments with different types
                ["StringProperty"] = "named string",
                ["IntProperty"] = 999,
                ["BoolProperty"] = false,
                ["DoubleProperty"] = 2.71,
                ["NullProperty"] = null,
                ["TypeProperty"] = "System.String"
            });

        // Act & Assert - Constructor arguments
        attributeEntry.GetProperty<string>("Arg0").Should().Be("string value");
        attributeEntry.GetProperty<int>("Arg1").Should().Be(42);
        attributeEntry.GetProperty<bool>("Arg2").Should().BeTrue();
        attributeEntry.GetProperty<double>("Arg3").Should().Be(3.14);
        attributeEntry.GetProperty<object?>("Arg4").Should().BeNull();

        // Act & Assert - Named arguments
        attributeEntry.GetProperty<string>("StringProperty").Should().Be("named string");
        attributeEntry.GetProperty<int>("IntProperty").Should().Be(999);
        attributeEntry.GetProperty<bool>("BoolProperty").Should().BeFalse();
        attributeEntry.GetProperty<double>("DoubleProperty").Should().Be(2.71);
        attributeEntry.GetProperty<object?>("NullProperty").Should().BeNull();
        attributeEntry.GetProperty<string>("TypeProperty").Should().Be("System.String");
    }

    [Fact]
    public void AttributeEntry_WithEmptyProperties_HasOnlyRequiredAttributeProperties()
    {
        // Arrange - Simulating simple attribute like [Serializable]
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "System.SerializableAttribute",
            "TestClass",
            "Test.Namespace",
            "Type");

        // Act & Assert - Should have standard attribute properties but no arguments
        attributeEntry.HasProperty(nameof(AttributeNode.TypeName)).Should().BeTrue();
        attributeEntry.HasProperty(nameof(AttributeNode.TargetKind)).Should().BeTrue();
        attributeEntry.HasProperty(nameof(AttributeNode.TargetMemberName)).Should().BeTrue();

        // Should not have constructor or named arguments
        attributeEntry.HasProperty("Arg0").Should().BeFalse();
        attributeEntry.Properties.Keys.Should().NotContain(k => k.StartsWith("Arg"));
    }

    [Fact]
    public void AttributeEntry_WithMultipleConstructorArguments_IndexesArgumentsCorrectly()
    {
        // Arrange - Simulating attribute with many constructor arguments
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "TestMultiArgAttribute",
            "TestClass",
            "Test.Namespace",
            "Method",
            "TestMethod",
            new Dictionary<string, object?>
            {
                ["Arg0"] = "first",
                ["Arg1"] = "second",
                ["Arg2"] = "third",
                ["Arg3"] = "fourth",
                ["Arg4"] = "fifth"
            });

        // Act & Assert - All arguments should be indexed correctly
        for (int i = 0; i < 5; i++)
        {
            var expected = i switch
            {
                0 => "first",
                1 => "second",
                2 => "third",
                3 => "fourth",
                4 => "fifth",
                _ => throw new InvalidOperationException()
            };

            attributeEntry.HasProperty($"Arg{i}").Should().BeTrue();
            attributeEntry.GetProperty<string>($"Arg{i}").Should().Be(expected);
        }

        // Should not have extra arguments
        attributeEntry.HasProperty("Arg5").Should().BeFalse();
    }

    [Fact]
    public void AttributeEntry_WithSpecialCharactersInValues_HandlesValuesCorrectly()
    {
        // Arrange - Testing special characters and edge cases in attribute values
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "TestSpecialCharsAttribute",
            "TestClass",
            "Test.Namespace",
            "Property",
            "TestProperty",
            new Dictionary<string, object?>
            {
                ["Arg0"] = "String with \"quotes\" and 'apostrophes'",
                ["Arg1"] = "String with\nnewlines\tand\ttabs",
                ["Arg2"] = "Unicode: ñáéíóú",
                ["Arg3"] = "",  // Empty string
                ["Arg4"] = "   ",  // Whitespace only

                ["SpecialStringProperty"] = "Value with \\backslashes\\ and /forward/slashes/",
                ["EmptyStringProperty"] = "",
                ["WhitespaceProperty"] = "   \t\n   "
            });

        // Act & Assert
        attributeEntry.GetProperty<string>("Arg0").Should().Be("String with \"quotes\" and 'apostrophes'");
        attributeEntry.GetProperty<string>("Arg1").Should().Be("String with\nnewlines\tand\ttabs");
        attributeEntry.GetProperty<string>("Arg2").Should().Be("Unicode: ñáéíóú");
        attributeEntry.GetProperty<string>("Arg3").Should().Be("");
        attributeEntry.GetProperty<string>("Arg4").Should().Be("   ");

        attributeEntry.GetProperty<string>("SpecialStringProperty").Should().Be("Value with \\backslashes\\ and /forward/slashes/");
        attributeEntry.GetProperty<string>("EmptyStringProperty").Should().Be("");
        attributeEntry.GetProperty<string>("WhitespaceProperty").Should().Be("   \t\n   ");
    }

    [Fact]
    public void AttributeEntry_PropertyExtractionDoesNotConflictWithAttributeMetadata()
    {
        // Arrange - Testing that we can have attribute properties with the same names as metadata without conflict
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "TestAttributeMetadataAttribute",
            "TestClass",
            "Test.Namespace",
            "Property",
            "TestProperty",
            new Dictionary<string, object?>
            {
                // These should be stored as attribute argument/property values, separate from metadata
                ["Arg0"] = "legitimate constructor arg",
                ["CustomProperty"] = "legitimate named property",
                ["SomeOtherProperty"] = "another property"
            });

        // Act & Assert - Reserved properties should maintain their correct values from factory setup
        attributeEntry.GetProperty<string>(nameof(AttributeNode.TypeName)).Should().Be("TestAttributeMetadataAttribute");
        attributeEntry.GetProperty<string>(nameof(AttributeNode.TargetKind)).Should().Be("Property");
        attributeEntry.GetProperty<string>(nameof(AttributeNode.TargetMemberName)).Should().Be("TestProperty");

        // Regular properties should work normally
        attributeEntry.GetProperty<string>("Arg0").Should().Be("legitimate constructor arg");
        attributeEntry.GetProperty<string>("CustomProperty").Should().Be("legitimate named property");
        attributeEntry.GetProperty<string>("SomeOtherProperty").Should().Be("another property");

        // Verify that we have all expected properties but no conflicts
        attributeEntry.Properties.Should().HaveCount(6); // 3 metadata + 3 attribute properties
    }

    [Theory]
    [InlineData("Type", null)]
    [InlineData("Property", "TestProperty")]
    [InlineData("Method", "TestMethod")]
    [InlineData("Parameter", "param1")]
    [InlineData("Field", "TestField")]
    public void AttributeEntry_WithDifferentTargetKinds_StoresTargetInformationCorrectly(string targetKind, string? targetMemberName)
    {
        // Arrange
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "TestTargetAttribute",
            "TestClass",
            "Test.Namespace",
            targetKind,
            targetMemberName,
            new Dictionary<string, object?>
            {
                ["Arg0"] = "test value"
            });

        // Act & Assert
        attributeEntry.GetProperty<string>(nameof(AttributeNode.TargetKind)).Should().Be(targetKind);
        attributeEntry.GetProperty<string?>(nameof(AttributeNode.TargetMemberName)).Should().Be(targetMemberName);

        // Verify other properties are still accessible
        attributeEntry.GetProperty<string>("Arg0").Should().Be("test value");
        attributeEntry.EntryType.Should().Be(MetadataEntryType.Attribute);
    }

    [Fact]
    public void AttributeEntry_BuildsAttributeNodeCorrectly_FromExtractedProperties()
    {
        // Arrange - Create an attribute entry with complex data
        var attributeEntry = MetadataEntryFactory.CreateAttributeEntry(
            "System.ComponentModel.DataAnnotations.StringLengthAttribute",
            "TestClass",
            "Test.Namespace",
            "Property",
            "Name",
            new Dictionary<string, object?>
            {
                ["Arg0"] = 50,                          // maximumLength constructor arg
                ["MinimumLength"] = 5,                  // Named property
                ["ErrorMessage"] = "Invalid length"    // Named property
            });

        // Act - Simulate building an AttributeNode (this tests the integration)
        var attributeNode = new AttributeNode
        {
            TypeName = attributeEntry.GetProperty<string>(nameof(AttributeNode.TypeName))!,
            TargetKind = attributeEntry.GetProperty<string>(nameof(AttributeNode.TargetKind))!,
            TargetMemberName = attributeEntry.GetProperty<string?>(nameof(AttributeNode.TargetMemberName)),
            ConstructorArguments = ExtractConstructorArguments(attributeEntry),
            NamedArguments = ExtractNamedArguments(attributeEntry)
        };

        // Assert
        attributeNode.TypeName.Should().Be("System.ComponentModel.DataAnnotations.StringLengthAttribute");
        attributeNode.TargetKind.Should().Be("Property");
        attributeNode.TargetMemberName.Should().Be("Name");

        attributeNode.ConstructorArguments.Should().HaveCount(1);
        attributeNode.ConstructorArguments[0].Value.Should().Be(50);

        attributeNode.NamedArguments.Should().HaveCount(2);
        attributeNode.NamedArguments.Should().Contain(na => na.Name == "MinimumLength" && Equals(na.Value, 5));
        attributeNode.NamedArguments.Should().Contain(na => na.Name == "ErrorMessage" && Equals(na.Value, "Invalid length"));
    }

    /// <summary>
    /// Helper method that simulates how the AssemblyAnalyzer extracts constructor arguments.
    /// This tests the integration between MetadataEntry properties and AttributeNode construction.
    /// </summary>
    private static List<AttributeValue> ExtractConstructorArguments(MetadataEntry attributeEntry)
    {
        var constructorArgs = new List<AttributeValue>();

        // Look for properties that start with "Arg" followed by a number
        foreach (var kvp in attributeEntry.Properties)
        {
            if (kvp.Key.StartsWith("Arg") && int.TryParse(kvp.Key[3..], out _))
            {
                constructorArgs.Add(new AttributeValue { Value = kvp.Value });
            }
        }

        return constructorArgs;
    }

    /// <summary>
    /// Helper method that simulates how the AssemblyAnalyzer extracts named arguments.
    /// This tests the integration between MetadataEntry properties and AttributeNode construction.
    /// </summary>
    private static List<AttributeValue> ExtractNamedArguments(MetadataEntry attributeEntry)
    {
        var namedArgs = new List<AttributeValue>();

        // Look for properties that are NOT reserved attribute metadata or constructor args
        var reservedProperties = new HashSet<string>
        {
            nameof(AttributeNode.TypeName),
            nameof(AttributeNode.TargetKind),
            nameof(AttributeNode.TargetMemberName)
        };

        foreach (var kvp in attributeEntry.Properties)
        {
            bool isReserved = reservedProperties.Contains(kvp.Key);
            bool isConstructorArg = kvp.Key.StartsWith("Arg") && int.TryParse(kvp.Key[3..], out _);

            if (!isReserved && !isConstructorArg)
            {
                namedArgs.Add(new AttributeValue { Name = kvp.Key, Value = kvp.Value });
            }
        }

        return namedArgs;
    }

    [Fact]
    public void AttributeValue_AllProperties_WorkCorrectly()
    {
        // Test all properties of AttributeValue work correctly
        var testCases = new (object? value, string? name, string? expectedType)[]
        {
            (true, "BoolValue", "Boolean"),
            (42, "IntValue", "Int32"),
            (3.14, "DoubleValue", "Double"),
            ("Hello", "StringValue", "String"),
            (null, "NullValue", null),
        };

        foreach (var (value, name, expectedType) in testCases)
        {
            // Act
            var attributeValue = new AttributeValue
            {
                Name = name,
                Value = value,
                ValueType = expectedType
            };

            // Assert
            attributeValue.Name.Should().Be(name, "Name should be preserved");
            attributeValue.Value.Should().Be(value, "Value should be preserved exactly");
            attributeValue.ValueType.Should().Be(expectedType, "ValueType should be preserved");
            
            var stringRepresentation = attributeValue.ToString();
            if (name != null)
            {
                stringRepresentation.Should().Contain(name, "String representation should contain name");
            }
        }
    }

    [Fact]
    public void AttributeValue_ToString_FormatsCorrectly()
    {
        // Test string representation formatting
        var namedValue = new AttributeValue
        {
            Name = "ErrorMessage",
            Value = "This is required",
            ValueType = "String"
        };

        var unnamedValue = new AttributeValue
        {
            Name = null,
            Value = 42,
            ValueType = "Int32"
        };

        var emptyNameValue = new AttributeValue
        {
            Name = "",
            Value = true,
            ValueType = "Boolean"
        };

        // Assert
        namedValue.ToString().Should().Be("ErrorMessage = This is required");
        unnamedValue.ToString().Should().Be("42");
        emptyNameValue.ToString().Should().Be("True"); // Empty name treated as unnamed
    }

    [Fact]
    public void AttributeNode_GetValue_WorksCorrectly()
    {
        // Arrange
        var attributeNode = new AttributeNode
        {
            TypeName = "TestAttribute",
            TargetKind = "Property",
            ConstructorArguments = new List<AttributeValue>
            {
                new() { Value = 100, ValueType = "Int32" },
                new() { Value = "Constructor string", ValueType = "String" }
            },
            NamedArguments = new List<AttributeValue>
            {
                new() { Name = "ErrorMessage", Value = "Named string", ValueType = "String" },
                new() { Name = "MinLength", Value = 5, ValueType = "Int32" }
            }
        };

        // Act & Assert
        attributeNode.GetValue<int>("Arg0").Should().Be(100, "Should get constructor argument by index");
        attributeNode.GetValue<string>("Arg1").Should().Be("Constructor string", "Should get constructor string");
        attributeNode.GetValue<string>("ErrorMessage").Should().Be("Named string", "Should get named argument");
        attributeNode.GetValue<int>("MinLength").Should().Be(5, "Should get named integer");
        attributeNode.GetValue<string>("NonExistent").Should().BeNull("Should return null for non-existent value");
        attributeNode.GetValue<int>("ErrorMessage").Should().Be(0, "Should return default for wrong type");
    }

    [Fact]
    public void AttributeNode_Values_ComputesCorrectly()
    {
        // Arrange
        var attributeNode = new AttributeNode
        {
            TypeName = "TestAttribute",
            TargetKind = "Property",
            ConstructorArguments = new List<AttributeValue>
            {
                new() { Value = "First", ValueType = "String" },
                new() { Value = 42, ValueType = "Int32" }
            },
            NamedArguments = new List<AttributeValue>
            {
                new() { Name = "NamedProp", Value = true, ValueType = "Boolean" },
                new() { Name = "AnotherProp", Value = 3.14, ValueType = "Double" }
            }
        };

        // Act
        var values = attributeNode.Values;

        // Assert
        values.Should().HaveCount(4, "Should have 2 constructor args + 2 named args");
        values.Should().ContainKey("Arg0").WhoseValue.Should().Be("First");
        values.Should().ContainKey("Arg1").WhoseValue.Should().Be(42);
        values.Should().ContainKey("NamedProp").WhoseValue.Should().Be(true);
        values.Should().ContainKey("AnotherProp").WhoseValue.Should().Be(3.14);
    }

    [Fact]
    public void AttributeNode_Name_ExtractsShortName()
    {
        // Test the Name property which calls the internal GetShortAttributeName
        var testCases = new Dictionary<string, string>
        {
            { "System.ComponentModel.DataAnnotations.RequiredAttribute", "Required" },
            { "RequiredAttribute", "Required" },
            { "MyCustomAttribute", "MyCustom" },
            { "NotAnAttribute", "NotAn" }, // "NotAnAttribute"[..^9] = "NotAn"
            { "SomeClass", "SomeClass" }, // Doesn't end with 'Attribute'
            { "TestAttribute", "Test" },
            { "Attribute", "" }, // Just "Attribute" becomes empty
        };

        foreach (var (input, expected) in testCases)
        {
            // Act
            var attributeNode = new AttributeNode
            {
                TypeName = input,
                TargetKind = "Property"
            };

            // Assert
            attributeNode.Name.Should().Be(expected, $"Name extraction should work for '{input}'");
        }
    }
}
