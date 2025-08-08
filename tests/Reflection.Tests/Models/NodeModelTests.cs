namespace Reflection.Tests.Models;

/// <summary>
/// Tests for the various node model classes (TypeNode, PropertyNode, MethodNode, etc.).
/// </summary>
public sealed class NodeModelTests
{
    [Fact]
    public void TypeNode_WithValidData_SetsAllProperties()
    {
        // Arrange
        var name = "TestType";
        var nameSpace = "Test.Namespace";
        var typeKind = "Class";
        var properties = new List<PropertyNode> { new() { Name = "Prop1", PropertyType = "string" } };
        var methods = new List<MethodNode> { new() { Name = "Method1", Accessibility = "Public" } };
        var attributes = new List<AttributeNode> { new() { TypeName = "TestAttribute", TargetKind = "Type" } };

        // Act
        var typeNode = new TypeNode
        {
            Name = name,
            Namespace = nameSpace,
            TypeKind = typeKind,
            IsPublic = true,
            IsAbstract = false,
            IsSealed = false,
            Properties = properties,
            Methods = methods,
            Attributes = attributes
        };

        // Assert
        typeNode.Name.Should().Be(name);
        typeNode.Namespace.Should().Be(nameSpace);
        typeNode.TypeKind.Should().Be(typeKind);
        typeNode.IsPublic.Should().BeTrue();
        typeNode.IsAbstract.Should().BeFalse();
        typeNode.IsSealed.Should().BeFalse();
        typeNode.Properties.Should().BeEquivalentTo(properties);
        typeNode.Methods.Should().BeEquivalentTo(methods);
        typeNode.Attributes.Should().BeEquivalentTo(attributes);
    }

    [Fact]
    public void TypeNode_FullName_ReturnsCorrectFormat()
    {
        // Arrange
        var typeNode = new TypeNode
        {
            Name = "TestType",
            Namespace = "Test.Namespace",
            TypeKind = "Class"
        };

        // Act
        var fullName = typeNode.FullName;

        // Assert
        fullName.Should().Be("Test.Namespace.TestType");
    }

    [Fact]
    public void PropertyNode_WithValidData_SetsAllProperties()
    {
        // Arrange
        var name = "TestProperty";
        var propertyType = "System.String";
        var attributes = new List<AttributeNode> { new() { TypeName = "RequiredAttribute", TargetKind = "Property" } };

        // Act
        var propertyNode = new PropertyNode
        {
            Name = name,
            PropertyType = propertyType,
            Attributes = attributes
        };

        // Assert
        propertyNode.Name.Should().Be(name);
        propertyNode.PropertyType.Should().Be(propertyType);
        propertyNode.Attributes.Should().BeEquivalentTo(attributes);
    }

    [Fact]
    public void MethodNode_WithValidData_SetsAllProperties()
    {
        // Arrange
        var name = "TestMethod";
        var returnType = "void";
        var accessibility = "Public";
        var parameters = new List<ParameterNode>
        {
            new() { Name = "param1", ParameterType = "string" }
        };
        var attributes = new List<AttributeNode> { new() { TypeName = "TestAttribute", TargetKind = "Method" } };

        // Act
        var methodNode = new MethodNode
        {
            Name = name,
            ReturnType = returnType,
            Accessibility = accessibility,
            IsStatic = true,
            IsConstructor = false,
            Parameters = parameters,
            Attributes = attributes
        };

        // Assert
        methodNode.Name.Should().Be(name);
        methodNode.ReturnType.Should().Be(returnType);
        methodNode.Accessibility.Should().Be(accessibility);
        methodNode.IsStatic.Should().BeTrue();
        methodNode.IsConstructor.Should().BeFalse();
        methodNode.Parameters.Should().BeEquivalentTo(parameters);
        methodNode.Attributes.Should().BeEquivalentTo(attributes);
    }

    [Fact]
    public void ParameterNode_WithValidData_SetsAllProperties()
    {
        // Arrange
        var name = "testParam";
        var parameterType = "System.Int32";
        var hasDefaultValue = true;
        var defaultValue = "0";

        // Act
        var parameterNode = new ParameterNode
        {
            Name = name,
            ParameterType = parameterType,
            HasDefaultValue = hasDefaultValue,
            DefaultValue = defaultValue
        };

        // Assert
        parameterNode.Name.Should().Be(name);
        parameterNode.ParameterType.Should().Be(parameterType);
        parameterNode.HasDefaultValue.Should().Be(hasDefaultValue);
        parameterNode.DefaultValue.Should().Be(defaultValue);
    }

    [Fact]
    public void AttributeNode_WithValidData_SetsAllProperties()
    {
        // Arrange
        var typeName = "System.ComponentModel.DataAnnotations.RequiredAttribute";
        var targetKind = "Property";
        var targetMemberName = "TestProperty";
        var constructorArgs = new List<AttributeValue>
        {
            new() { Value = "Error message" }
        };
        var namedArgs = new List<AttributeValue>
        {
            new() { Name = "AllowEmptyStrings", Value = false }
        };

        // Act
        var attributeNode = new AttributeNode
        {
            TypeName = typeName,
            TargetKind = targetKind,
            TargetMemberName = targetMemberName,
            ConstructorArguments = constructorArgs,
            NamedArguments = namedArgs
        };

        // Assert
        attributeNode.TypeName.Should().Be(typeName);
        attributeNode.TargetKind.Should().Be(targetKind);
        attributeNode.TargetMemberName.Should().Be(targetMemberName);
        attributeNode.ConstructorArguments.Should().BeEquivalentTo(constructorArgs);
        attributeNode.NamedArguments.Should().BeEquivalentTo(namedArgs);
    }

    [Fact]
    public void AttributeValue_WithValidData_SetsAllProperties()
    {
        // Arrange
        var name = "PropertyName";
        var value = "PropertyValue";

        // Act
        var attributeValue = new AttributeValue
        {
            Name = name,
            Value = value
        };

        // Assert
        attributeValue.Name.Should().Be(name);
        attributeValue.Value.Should().Be(value);
    }

    [Fact]
    public void NamespaceNode_WithValidData_SetsAllProperties()
    {
        // Arrange
        var name = "Test.Namespace";
        var types = new List<TypeNode>
        {
            new() { Name = "Type1", Namespace = name, TypeKind = "Class" },
            new() { Name = "Type2", Namespace = name, TypeKind = "Class" }
        };

        // Act
        var namespaceNode = new NamespaceNode
        {
            Name = name,
            Types = types
        };

        // Assert
        namespaceNode.Name.Should().Be(name);
        namespaceNode.Types.Should().BeEquivalentTo(types);
        namespaceNode.Types.Should().HaveCount(2);
    }

    [Fact]
    public void AssemblyNode_WithValidData_SetsAllProperties()
    {
        // Arrange
        var name = "TestAssembly";
        var fullName = "TestAssembly, Version=1.0.0.0";
        var namespaces = new List<NamespaceNode>
        {
            new() { Name = "Namespace1", Types = [] },
            new() { Name = "Namespace2", Types = [] }
        };

        // Act
        var assemblyNode = new AssemblyNode
        {
            Name = name,
            FullName = fullName,
            Namespaces = namespaces
        };

        // Assert
        assemblyNode.Name.Should().Be(name);
        assemblyNode.FullName.Should().Be(fullName);
        assemblyNode.Namespaces.Should().BeEquivalentTo(namespaces);
    }

    [Fact]
    public void AssemblyNode_AllTypes_ReturnsAllTypesFromAllNamespaces()
    {
        // Arrange
        var type1 = new TypeNode { Name = "Type1", Namespace = "Namespace1", TypeKind = "Class" };
        var type2 = new TypeNode { Name = "Type2", Namespace = "Namespace1", TypeKind = "Class" };
        var type3 = new TypeNode { Name = "Type3", Namespace = "Namespace2", TypeKind = "Class" };

        var assemblyNode = new AssemblyNode
        {
            Name = "TestAssembly",
            FullName = "TestAssembly, Version=1.0.0.0",
            Namespaces = new List<NamespaceNode>
            {
                new() { Name = "Namespace1", Types = [type1, type2] },
                new() { Name = "Namespace2", Types = [type3] }
            }
        };

        // Act
        var allTypes = assemblyNode.AllTypes.ToList();

        // Assert
        allTypes.Should().HaveCount(3);
        allTypes.Should().Contain(type1);
        allTypes.Should().Contain(type2);
        allTypes.Should().Contain(type3);
    }

    [Fact]
    public void AssemblyNode_FindType_WithValidFullName_ReturnsType()
    {
        // Arrange
        var type1 = new TypeNode { Name = "Type1", Namespace = "Namespace1", TypeKind = "Class" };
        var type2 = new TypeNode { Name = "Type2", Namespace = "Namespace2", TypeKind = "Class" };

        var assemblyNode = new AssemblyNode
        {
            Name = "TestAssembly",
            FullName = "TestAssembly, Version=1.0.0.0",
            Namespaces = new List<NamespaceNode>
            {
                new() { Name = "Namespace1", Types = [type1] },
                new() { Name = "Namespace2", Types = [type2] }
            }
        };

        // Act
        var foundType = assemblyNode.FindType("Namespace2.Type2");

        // Assert
        foundType.Should().Be(type2);
    }

    [Fact]
    public void AssemblyNode_FindType_WithInvalidFullName_ReturnsNull()
    {
        // Arrange
        var assemblyNode = new AssemblyNode
        {
            Name = "TestAssembly",
            FullName = "TestAssembly, Version=1.0.0.0",
            Namespaces = []
        };

        // Act
        var foundType = assemblyNode.FindType("NonExistent.Type");

        // Assert
        foundType.Should().BeNull();
    }
}
