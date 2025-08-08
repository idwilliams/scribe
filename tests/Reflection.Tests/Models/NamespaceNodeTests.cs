using Scribe.Reflection;

namespace Reflection.Tests.Models;

public class NamespaceNodeTests
{
    [Fact]
    public void NamespaceNode_DefaultProperties_InitializesCorrectly()
    {
        // Arrange & Act
        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models"
        };

        // Assert
        namespaceNode.Name.Should().Be("MyProject.Models");
        namespaceNode.Types.Should().NotBeNull();
        namespaceNode.Types.Should().BeEmpty();
    }

    [Fact]
    public void FindType_WithValidTypeName_ReturnsCorrectType()
    {
        // Arrange
        var type1 = new TypeNode { Name = "Person", Namespace = "MyProject.Models", TypeKind = "Class" };
        var type2 = new TypeNode { Name = "Employee", Namespace = "MyProject.Models", TypeKind = "Class" };
        var type3 = new TypeNode { Name = "Customer", Namespace = "MyProject.Models", TypeKind = "Class" };

        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models",
            Types = [type1, type2, type3]
        };

        // Act
        var foundType = namespaceNode.FindType("Employee");

        // Assert
        foundType.Should().BeSameAs(type2);
        foundType?.Name.Should().Be("Employee");
    }

    [Fact]
    public void FindType_WithNonExistentTypeName_ReturnsNull()
    {
        // Arrange
        var type1 = new TypeNode { Name = "Person", Namespace = "MyProject.Models", TypeKind = "Class" };
        var type2 = new TypeNode { Name = "Employee", Namespace = "MyProject.Models", TypeKind = "Class" };

        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models",
            Types = [type1, type2]
        };

        // Act
        var foundType = namespaceNode.FindType("NonExistent");

        // Assert
        foundType.Should().BeNull();
    }

    [Fact]
    public void FindType_WithEmptyTypes_ReturnsNull()
    {
        // Arrange
        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models"
        };

        // Act
        var foundType = namespaceNode.FindType("AnyType");

        // Assert
        foundType.Should().BeNull();
    }

    [Fact]
    public void FindType_WithNullOrEmptyTypeName_ReturnsNull()
    {
        // Arrange
        var type1 = new TypeNode { Name = "Person", Namespace = "MyProject.Models", TypeKind = "Class" };
        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models",
            Types = [type1]
        };

        // Act & Assert
        namespaceNode.FindType(null!).Should().BeNull();
        namespaceNode.FindType("").Should().BeNull();
        namespaceNode.FindType("   ").Should().BeNull(); // Only whitespace
    }

    [Fact]
    public void FindTypeByFullName_WithValidFullName_ReturnsCorrectType()
    {
        // Arrange
        var type1 = new TypeNode { Name = "Person", Namespace = "MyProject.Models", TypeKind = "Class" };
        var type2 = new TypeNode { Name = "Employee", Namespace = "MyProject.Models", TypeKind = "Class" };
        var type3 = new TypeNode { Name = "Person", Namespace = "MyProject.ViewModels", TypeKind = "Class" }; // Same name, different namespace

        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models",
            Types = [type1, type2, type3]
        };

        // Act
        var foundType = namespaceNode.FindTypeByFullName("MyProject.Models.Employee");

        // Assert
        foundType.Should().BeSameAs(type2);
        foundType?.Name.Should().Be("Employee");
        foundType?.Namespace.Should().Be("MyProject.Models");
    }

    [Fact]
    public void FindTypeByFullName_WithNonExistentFullName_ReturnsNull()
    {
        // Arrange
        var type1 = new TypeNode { Name = "Person", Namespace = "MyProject.Models", TypeKind = "Class" };
        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models",
            Types = [type1]
        };

        // Act
        var foundType = namespaceNode.FindTypeByFullName("MyProject.Models.NonExistent");

        // Assert
        foundType.Should().BeNull();
    }

    [Fact]
    public void FindTypeByFullName_WithDifferentNamespace_ReturnsNull()
    {
        // Arrange
        var type1 = new TypeNode { Name = "Person", Namespace = "MyProject.Models", TypeKind = "Class" };
        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models",
            Types = [type1]
        };

        // Act
        var foundType = namespaceNode.FindTypeByFullName("AnotherProject.Models.Person");

        // Assert
        foundType.Should().BeNull();
    }

    [Fact]
    public void FindTypeByFullName_WithNullOrEmptyFullName_ReturnsNull()
    {
        // Arrange
        var type1 = new TypeNode { Name = "Person", Namespace = "MyProject.Models", TypeKind = "Class" };
        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models",
            Types = [type1]
        };

        // Act & Assert
        namespaceNode.FindTypeByFullName(null!).Should().BeNull();
        namespaceNode.FindTypeByFullName("").Should().BeNull();
        namespaceNode.FindTypeByFullName("   ").Should().BeNull();
    }

    [Fact]
    public void FindType_CaseSensitive_ReturnsCorrectResult()
    {
        // Arrange
        var type1 = new TypeNode { Name = "Person", Namespace = "MyProject.Models", TypeKind = "Class" };
        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models",
            Types = [type1]
        };

        // Act & Assert
        namespaceNode.FindType("Person").Should().BeSameAs(type1);
        namespaceNode.FindType("person").Should().BeNull(); // Case sensitive
        namespaceNode.FindType("PERSON").Should().BeNull(); // Case sensitive
    }

    [Fact]
    public void FindTypeByFullName_CaseSensitive_ReturnsCorrectResult()
    {
        // Arrange
        var type1 = new TypeNode { Name = "Person", Namespace = "MyProject.Models", TypeKind = "Class" };
        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models",
            Types = [type1]
        };

        // Act & Assert
        namespaceNode.FindTypeByFullName("MyProject.Models.Person").Should().BeSameAs(type1);
        namespaceNode.FindTypeByFullName("myproject.models.person").Should().BeNull(); // Case sensitive
        namespaceNode.FindTypeByFullName("MyProject.Models.person").Should().BeNull(); // Case sensitive
    }

    [Fact]
    public void ToString_ReturnsNamespaceName()
    {
        // Arrange
        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Business.Services"
        };

        // Act
        var stringRepresentation = namespaceNode.ToString();

        // Assert
        stringRepresentation.Should().Be("MyProject.Business.Services");
    }

    [Fact]
    public void NamespaceNode_WithMultipleTypesWithSameName_ReturnsFirst()
    {
        // This tests the behavior when there are multiple types with the same name
        // (which shouldn't happen in practice, but we should test the behavior)
        
        // Arrange
        var type1 = new TypeNode { Name = "Person", Namespace = "MyProject.Models", TypeKind = "Class" };
        var type2 = new TypeNode { Name = "Person", Namespace = "MyProject.Models", TypeKind = "Class" }; // Duplicate name
        var type3 = new TypeNode { Name = "Employee", Namespace = "MyProject.Models", TypeKind = "Class" };

        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models",
            Types = [type1, type2, type3]
        };

        // Act
        var foundType = namespaceNode.FindType("Person");

        // Assert
        foundType.Should().BeSameAs(type1, "Should return the first match");
    }

    [Fact]
    public void NamespaceNode_EdgeCaseNames_HandledCorrectly()
    {
        // Arrange & Act
        var emptyNamespace = new NamespaceNode { Name = "" };
        var singleCharNamespace = new NamespaceNode { Name = "A" };
        var deepNamespace = new NamespaceNode { Name = "Level1.Level2.Level3.Level4.Level5" };
        var specialCharNamespace = new NamespaceNode { Name = "My_Project.Special$Namespace" };

        // Assert
        emptyNamespace.ToString().Should().Be("");
        singleCharNamespace.ToString().Should().Be("A");
        deepNamespace.ToString().Should().Be("Level1.Level2.Level3.Level4.Level5");
        specialCharNamespace.ToString().Should().Be("My_Project.Special$Namespace");
    }

    [Fact]
    public void Types_CollectionModification_WorksCorrectly()
    {
        // Arrange
        var namespaceNode = new NamespaceNode
        {
            Name = "MyProject.Models"
        };

        var type1 = new TypeNode { Name = "Person", Namespace = "MyProject.Models", TypeKind = "Class" };
        var type2 = new TypeNode { Name = "Employee", Namespace = "MyProject.Models", TypeKind = "Class" };

        // Act - Add types
        namespaceNode.Types.Add(type1);
        namespaceNode.Types.Add(type2);

        // Assert - types were added
        namespaceNode.Types.Should().HaveCount(2);
        namespaceNode.FindType("Person").Should().BeSameAs(type1);
        namespaceNode.FindType("Employee").Should().BeSameAs(type2);

        // Act - Remove a type
        namespaceNode.Types.Remove(type1);

        // Assert - type was removed
        namespaceNode.Types.Should().HaveCount(1);
        namespaceNode.FindType("Person").Should().BeNull();
        namespaceNode.FindType("Employee").Should().BeSameAs(type2);

        // Act - Clear all types
        namespaceNode.Types.Clear();

        // Assert - all types removed
        namespaceNode.Types.Should().BeEmpty();
        namespaceNode.FindType("Employee").Should().BeNull();
    }
}
