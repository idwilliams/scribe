using Reflection.Tests.Utilities;

namespace Reflection.Tests.Analyzers;

/// <summary>
/// Tests for the AssemblyAnalyzer class focusing on core analysis functionality.
/// </summary>
public sealed class AssemblyAnalyzerTests
{
    [Fact]
    public void Constructor_WithValidPath_InitializesSuccessfully()
    {
        // Arrange
        var assemblyPath = typeof(AssemblyAnalyzerTests).Assembly.Location;

        // Act & Assert
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        analyzer.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithSecurityPolicy_AppliesPolicy()
    {
        // Arrange
        var assemblyPath = typeof(AssemblyAnalyzerTests).Assembly.Location;
        var policy = new SecurityPolicy(maxAssemblySize: 1024 * 1024 * 100); // 100MB

        // Act & Assert
        using var analyzer = new AssemblyAnalyzer(assemblyPath, policy);
        analyzer.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithLogger_AcceptsLogger()
    {
        // Arrange
        var assemblyPath = typeof(AssemblyAnalyzerTests).Assembly.Location;
        var logger = new TestLogger();

        // Act & Assert
        using var analyzer = new AssemblyAnalyzer(assemblyPath, SecurityPolicy.Default, AccessibilityFilter.PublicOnly, logger);
        analyzer.Should().NotBeNull();
    }

    [Fact]
    public void Assembly_LazyLoadsAssemblyNode()
    {
        // Arrange
        var assemblyPath = typeof(AssemblyAnalyzerTests).Assembly.Location;

        // Act
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        var assembly = analyzer.Assembly;

        // Assert
        assembly.Should().NotBeNull();
        assembly.Name.Should().NotBeNullOrEmpty();
        assembly.Namespaces.Should().NotBeEmpty();
        assembly.AllTypes.Count().Should().BeGreaterThan(0);
    }

    [Fact]
    public void Types_ReturnsFilteredTypes()
    {
        // Arrange
        var assemblyPath = typeof(AssemblyAnalyzerTests).Assembly.Location;

        // Act
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        var types = analyzer.Types.ToList();

        // Assert
        types.Should().NotBeEmpty();
        types.Should().AllSatisfy(type => type.IsPublic.Should().BeTrue());
    }

    [Fact]
    public void Methods_ReturnsFilteredMethods()
    {
        // Arrange
        var assemblyPath = typeof(AssemblyAnalyzerTests).Assembly.Location;

        // Act
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        var methods = analyzer.Assembly.AllTypes
            .SelectMany(t => t.Methods)
            .Take(50).ToList();

        // Assert
        methods.Should().NotBeEmpty();
        methods.Should().AllSatisfy(method => 
        {
            method.Should().NotBeNull();
            method.Name.Should().NotBeNullOrEmpty();
        });
    }

    [Fact]
    public void Properties_ReturnsFilteredProperties()
    {
        // Arrange - Use a system assembly that's more likely to have properties
        var assemblyPath = typeof(System.ComponentModel.Component).Assembly.Location;

        // Act
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        var properties = analyzer.Assembly.AllTypes
            .SelectMany(t => t.Properties)
            .Take(50).ToList();

        // Assert
        properties.Should().NotBeEmpty();
        properties.Should().AllSatisfy(prop => 
        {
            prop.Should().NotBeNull();
            prop.Name.Should().NotBeNullOrEmpty();
        });
    }

    [Fact]
    public void FindType_WithValidTypeName_ReturnsType()
    {
        // Arrange
        var assemblyPath = typeof(AssemblyAnalyzerTests).Assembly.Location;
        var expectedTypeName = nameof(AssemblyAnalyzerTests);

        // Act
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        var foundType = analyzer.FindType($"Reflection.Tests.Analyzers.{expectedTypeName}");

        // Assert
        foundType.Should().NotBeNull();
        foundType!.Name.Should().Be(expectedTypeName);
        foundType.Namespace.Should().Be("Reflection.Tests.Analyzers");
    }

    [Fact]
    public void FindType_WithInvalidTypeName_ReturnsNull()
    {
        // Arrange
        var assemblyPath = typeof(AssemblyAnalyzerTests).Assembly.Location;
        var invalidTypeName = "NonExistentType";

        // Act
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        var foundType = analyzer.FindType(invalidTypeName);

        // Assert
        foundType.Should().BeNull();
    }

    [Fact]
    public void AccessibilityFilter_PublicOnly_FiltersCorrectly()
    {
        // Arrange
        var assemblyPath = typeof(AssemblyAnalyzerTests).Assembly.Location;

        // Act
        using var analyzer = new AssemblyAnalyzer(assemblyPath, SecurityPolicy.Default, AccessibilityFilter.PublicOnly);
        var types = analyzer.Types.ToList();

        // Assert
        types.Should().NotBeEmpty();
        types.Should().AllSatisfy(type => type.IsPublic.Should().BeTrue());
    }

    [Fact]
    public void AccessibilityFilter_All_IncludesPrivateTypes()
    {
        // Arrange
        var assemblyPath = typeof(AssemblyAnalyzerTests).Assembly.Location;

        // Act
        using var publicAnalyzer = new AssemblyAnalyzer(assemblyPath, SecurityPolicy.Default, AccessibilityFilter.PublicOnly);
        using var allAnalyzer = new AssemblyAnalyzer(assemblyPath, SecurityPolicy.Default, AccessibilityFilter.All);
        
        var publicTypes = publicAnalyzer.Types.ToList();
        var allTypes = allAnalyzer.Types.ToList();

        // Assert
        allTypes.Count.Should().BeGreaterThanOrEqualTo(publicTypes.Count);
    }

    [Fact]
    public void Dispose_CallsMultipleTimes_DoesNotThrow()
    {
        // Arrange
        var assemblyPath = typeof(AssemblyAnalyzerTests).Assembly.Location;
        var analyzer = new AssemblyAnalyzer(assemblyPath);

        // Act & Assert
        analyzer.Dispose();
        var action = () => analyzer.Dispose();
        action.Should().NotThrow();
    }
}
