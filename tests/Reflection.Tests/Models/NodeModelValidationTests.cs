using System.Text.Json;

namespace Reflection.Tests.Models;

/// <summary>
/// Comprehensive tests for Node model validation, serialization, and edge cases.
/// Improves coverage for data model classes.
/// </summary>
public sealed class NodeModelValidationTests
{
    [Fact]
    public void TypeNode_ValidationProperties_WorkCorrectly()
    {
        // Arrange & Act
        var typeNode = new TypeNode
        {
            Name = "TestType",
            Namespace = "Test.Namespace",
            TypeKind = "Class"
        };

        // Assert
        typeNode.IsValid().Should().BeTrue("Type with required properties should be valid");
        typeNode.FullName.Should().Be("Test.Namespace.TestType");
        typeNode.ToString().Should().Contain("TestType");
        typeNode.ToString().Should().Contain("Class");
    }

    [Fact]
    public void TypeNode_WithEmptyNamespace_HandlesCorrectly()
    {
        // Arrange & Act
        var typeNode = new TypeNode
        {
            Name = "GlobalType",
            Namespace = "",
            TypeKind = "Class"
        };

        // Assert
        typeNode.FullName.Should().Be("GlobalType", "Empty namespace should result in just the type name");
        typeNode.IsValid().Should().BeTrue();
    }

    [Fact]
    public void TypeNode_WithNullNamespace_HandlesCorrectly()
    {
        // Arrange & Act
        var typeNode = new TypeNode
        {
            Name = "GlobalType",
            Namespace = null!,
            TypeKind = "Class"
        };

        // Assert
        typeNode.FullName.Should().Be("GlobalType", "Null namespace should result in just the type name");
    }

    [Fact]
    public void PropertyNode_ValidationProperties_WorkCorrectly()
    {
        // Arrange & Act
        var propertyNode = new PropertyNode
        {
            Name = "TestProperty",
            PropertyType = "System.String",
            Accessibility = "Public",
            IsStatic = false,
            CanRead = true,
            CanWrite = true
        };

        // Assert
        propertyNode.IsValid().Should().BeTrue("Property with all required fields should be valid");
        propertyNode.ToString().Should().Contain("TestProperty");
        propertyNode.ToString().Should().Contain("System.String");
        propertyNode.IsReadWrite.Should().BeTrue("Property with both read and write should be read-write");
    }

    [Fact]
    public void PropertyNode_ReadOnlyProperty_IsIdentifiedCorrectly()
    {
        // Arrange & Act
        var readOnlyProperty = new PropertyNode
        {
            Name = "ReadOnlyProp",
            PropertyType = "int",
            CanRead = true,
            CanWrite = false
        };

        // Assert
        readOnlyProperty.IsReadOnly.Should().BeTrue();
        readOnlyProperty.IsWriteOnly.Should().BeFalse();
        readOnlyProperty.IsReadWrite.Should().BeFalse();
    }

    [Fact]
    public void PropertyNode_WriteOnlyProperty_IsIdentifiedCorrectly()
    {
        // Arrange & Act
        var writeOnlyProperty = new PropertyNode
        {
            Name = "WriteOnlyProp",
            PropertyType = "int",
            CanRead = false,
            CanWrite = true
        };

        // Assert
        writeOnlyProperty.IsReadOnly.Should().BeFalse();
        writeOnlyProperty.IsWriteOnly.Should().BeTrue();
        writeOnlyProperty.IsReadWrite.Should().BeFalse();
    }

    [Fact]
    public void MethodNode_ValidationProperties_WorkCorrectly()
    {
        // Arrange & Act
        var methodNode = new MethodNode
        {
            Name = "TestMethod",
            Accessibility = "Public",
            ReturnType = "void",
            IsStatic = false,
            IsConstructor = false,
            IsAbstract = false,
            IsVirtual = false,
            IsOverride = false
        };

        // Assert
        methodNode.IsValid().Should().BeTrue("Method with all required fields should be valid");
        methodNode.ToString().Should().Contain("TestMethod");
        methodNode.ToString().Should().Contain("Public");
        methodNode.IsInstance.Should().BeTrue("Non-static method should be instance method");
    }

    [Fact]
    public void MethodNode_StaticMethod_IsIdentifiedCorrectly()
    {
        // Arrange & Act
        var staticMethod = new MethodNode
        {
            Name = "StaticMethod",
            Accessibility = "Public",
            ReturnType = "string",
            IsStatic = true
        };

        // Assert
        staticMethod.IsStatic.Should().BeTrue();
        staticMethod.IsInstance.Should().BeFalse();
    }

    [Fact]
    public void MethodNode_Constructor_IsIdentifiedCorrectly()
    {
        // Arrange & Act
        var constructor = new MethodNode
        {
            Name = ".ctor",
            Accessibility = "Public",
            ReturnType = "void",
            IsConstructor = true
        };

        // Assert
        constructor.IsConstructor.Should().BeTrue();
        constructor.IsRegularMethod.Should().BeFalse();
    }

    [Fact]
    public void ParameterNode_ValidationProperties_WorkCorrectly()
    {
        // Arrange & Act
        var parameterNode = new ParameterNode
        {
            Name = "testParam",
            ParameterType = "System.String",
            Position = 0,
            IsOptional = false,
            DefaultValue = null,
            IsOut = false,
            IsRef = false,
            IsParams = false
        };

        // Assert
        parameterNode.IsValid().Should().BeTrue("Parameter with all required fields should be valid");
        parameterNode.ToString().Should().Contain("testParam");
        parameterNode.ToString().Should().Contain("System.String");
        parameterNode.IsRequired.Should().BeTrue("Non-optional parameter should be required");
    }

    [Fact]
    public void ParameterNode_OptionalParameter_IsIdentifiedCorrectly()
    {
        // Arrange & Act
        var optionalParam = new ParameterNode
        {
            Name = "optionalParam",
            ParameterType = "int",
            Position = 1,
            IsOptional = true,
            DefaultValue = "42"
        };

        // Assert
        optionalParam.IsOptional.Should().BeTrue();
        optionalParam.IsRequired.Should().BeFalse();
        optionalParam.HasDefaultValue.Should().BeTrue();
    }

    [Fact]
    public void ParameterNode_RefParameter_IsIdentifiedCorrectly()
    {
        // Arrange & Act
        var refParam = new ParameterNode
        {
            Name = "refParam",
            ParameterType = "int",
            Position = 0,
            IsRef = true
        };

        // Assert
        refParam.IsRef.Should().BeTrue();
        refParam.IsOut.Should().BeFalse();
        refParam.IsPassByReference.Should().BeTrue();
    }

    [Fact]
    public void AttributeNode_ValidationProperties_WorkCorrectly()
    {
        // Arrange & Act
        var attributeNode = new AttributeNode
        {
            TypeName = "System.ComponentModel.DataAnnotations.RequiredAttribute",
            TargetKind = "Property",
            TargetMemberName = "TestProperty"
        };

        // Assert
        attributeNode.IsValid().Should().BeTrue("Attribute with all required fields should be valid");
        attributeNode.ToString().Should().Contain("RequiredAttribute");
        attributeNode.ShortName.Should().Be("Required");
        attributeNode.IsTargetingProperty.Should().BeTrue();
        attributeNode.IsTargetingType.Should().BeFalse();
        attributeNode.IsTargetingMethod.Should().BeFalse();
    }

    [Fact]
    public void AttributeNode_ShortNameExtraction_WorksCorrectly()
    {
        // Test various attribute type name formats
        var testCases = new[]
        {
            ("System.ComponentModel.DataAnnotations.RequiredAttribute", "Required"),
            ("RequiredAttribute", "Required"),
            ("MyCustomAttribute", "MyCustom"),
            ("SomeAttribute", "Some"),
            ("NotAnAttribute", "NotAnAttribute"), // Doesn't end with 'Attribute'
            ("Attribute", ""), // Just 'Attribute'
            ("", ""), // Empty string
        };

        foreach (var (input, expected) in testCases)
        {
            var attr = new AttributeNode { TypeName = input, TargetKind = "Type" };
            attr.ShortName.Should().Be(expected, $"Short name extraction should work for '{input}'");
        }
    }

    [Fact]
    public void NamespaceNode_ValidationProperties_WorkCorrectly()
    {
        // Arrange & Act
        var namespaceNode = new NamespaceNode
        {
            Name = "Test.Namespace",
            Types = new List<TypeNode>
            {
                new() { Name = "Type1", Namespace = "Test.Namespace", TypeKind = "Class" },
                new() { Name = "Type2", Namespace = "Test.Namespace", TypeKind = "Interface" }
            }
        };

        // Assert
        namespaceNode.IsValid().Should().BeTrue("Namespace with valid data should be valid");
        namespaceNode.ToString().Should().Contain("Test.Namespace");
        namespaceNode.TypeCount.Should().Be(2);
        namespaceNode.IsEmpty.Should().BeFalse();
    }

    [Fact]
    public void NamespaceNode_EmptyNamespace_IsIdentifiedCorrectly()
    {
        // Arrange & Act
        var emptyNamespace = new NamespaceNode
        {
            Name = "Empty.Namespace",
            Types = new List<TypeNode>()
        };

        // Assert
        emptyNamespace.IsEmpty.Should().BeTrue();
        emptyNamespace.TypeCount.Should().Be(0);
    }

    [Fact]
    public void AssemblyNode_ValidationProperties_WorkCorrectly()
    {
        // Arrange & Act
        var assemblyNode = new AssemblyNode
        {
            Name = "TestAssembly",
            FullName = "TestAssembly, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null",
            Location = @"C:\test\TestAssembly.dll",
            Namespaces = new List<NamespaceNode>
            {
                new() { Name = "TestNamespace", Types = new List<TypeNode>() }
            }
        };

        // Assert
        assemblyNode.IsValid().Should().BeTrue("Assembly with valid data should be valid");
        assemblyNode.ToString().Should().Contain("TestAssembly");
        assemblyNode.NamespaceCount.Should().Be(1);
        assemblyNode.TotalTypeCount.Should().Be(0); // No types in the namespace
    }

    [Fact]
    public void AllNodeTypes_JsonSerialization_WorksCorrectly()
    {
        // Test that all node types can be serialized to and from JSON
        var typeNode = new TypeNode
        {
            Name = "TestType",
            Namespace = "Test",
            TypeKind = "Class",
            IsPublic = true,
            Properties = new List<PropertyNode>
            {
                new() { Name = "Prop1", PropertyType = "string", CanRead = true, CanWrite = true }
            },
            Methods = new List<MethodNode>
            {
                new() { Name = "Method1", Accessibility = "Public", ReturnType = "void" }
            }
        };

        // Act - Serialize and deserialize
        var json = JsonSerializer.Serialize(typeNode, new JsonSerializerOptions { WriteIndented = true });
        var deserializedNode = JsonSerializer.Deserialize<TypeNode>(json);

        // Assert
        json.Should().NotBeEmpty("Should be able to serialize to JSON");
        deserializedNode.Should().NotBeNull("Should be able to deserialize from JSON");
        deserializedNode!.Name.Should().Be(typeNode.Name);
        deserializedNode.Properties.Should().HaveCount(1);
        deserializedNode.Methods.Should().HaveCount(1);
    }

    [Fact]
    public void NodeTypes_EqualityComparison_WorksCorrectly()
    {
        // Create two identical type nodes
        var typeNode1 = new TypeNode
        {
            Name = "TestType",
            Namespace = "Test",
            TypeKind = "Class"
        };

        var typeNode2 = new TypeNode
        {
            Name = "TestType",
            Namespace = "Test",
            TypeKind = "Class"
        };

        var differentTypeNode = new TypeNode
        {
            Name = "DifferentType",
            Namespace = "Test",
            TypeKind = "Class"
        };

        // Test equality (assuming ToString-based comparison)
        typeNode1.ToString().Should().Be(typeNode2.ToString(), "Identical nodes should have same string representation");
        typeNode1.ToString().Should().NotBe(differentTypeNode.ToString(), "Different nodes should have different string representation");
    }
}
