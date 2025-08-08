using System.Reflection;
using Reflection.Tests.Utilities;

namespace Reflection.Tests.Query;

/// <summary>
/// Comprehensive tests for MetadataQuery functionality.
/// Improves coverage for query building and execution logic.
/// </summary>
public sealed class MetadataQueryComprehensiveTests
{
    [Fact]
    public void MetadataQuery_BasicQuery_ReturnsExpectedResults()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var query = new MetadataQuery(analyzer);

        // Act
        var results = query
            .Types()
            .Where(t => t.IsPublic)
            .Take(10)
            .ToList();

        // Assert
        results.Should().NotBeEmpty("Should find public types in test assembly");
        results.Should().AllSatisfy(t => t.IsPublic.Should().BeTrue("All results should be public"));
    }

    [Fact]
    public void MetadataQuery_AttributeQuery_FindsAttributedMembers()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var query = new MetadataQuery(analyzer);

        // Act
        var attributedTypes = query
            .Types()
            .WithAttribute("Fact")
            .ToList();

        var attributedMethods = query
            .Methods()
            .WithAttribute("Fact")
            .ToList();

        // Assert
        // Note: Test methods have [Fact] attributes, so we should find some
        (attributedTypes.Count + attributedMethods.Count).Should().BeGreaterThan(0, 
            "Should find types or methods with [Fact] attributes");
    }

    [Fact]
    public void MetadataQuery_NamespaceFiltering_WorksCorrectly()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var query = new MetadataQuery(analyzer);

        // Act
        var reflectionTestTypes = query
            .Types()
            .InNamespace("Reflection.Tests")
            .ToList();

        var allTypes = query
            .Types()
            .ToList();

        // Assert
        reflectionTestTypes.Should().NotBeEmpty("Should find types in Reflection.Tests namespace");
        reflectionTestTypes.Count.Should().BeLessThanOrEqualTo(allTypes.Count, 
            "Filtered results should be subset of all results");
        reflectionTestTypes.Should().AllSatisfy(t => 
            t.Namespace.Should().StartWith("Reflection.Tests", "All results should be in specified namespace"));
    }

    [Fact]
    public void MetadataQuery_PropertyQuery_FindsPropertiesWithFilters()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var query = new MetadataQuery(analyzer);

        // Act
        var publicProperties = query
            .Properties()
            .Where(p => p.Accessibility == "Public")
            .ToList();

        var readOnlyProperties = query
            .Properties()
            .Where(p => p.CanRead && !p.CanWrite)
            .ToList();

        // Assert
        // Should find some properties in the test assembly
        publicProperties.Should().NotBeEmpty("Should find public properties");
        publicProperties.Should().AllSatisfy(p => 
            p.Accessibility.Should().Be("Public", "All results should be public"));

        if (readOnlyProperties.Any())
        {
            readOnlyProperties.Should().AllSatisfy(p =>
            {
                p.CanRead.Should().BeTrue("Read-only properties should be readable");
                p.CanWrite.Should().BeFalse("Read-only properties should not be writable");
            });
        }
    }

    [Fact]
    public void MetadataQuery_MethodQuery_FindsMethodsWithFilters()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var query = new MetadataQuery(analyzer);

        // Act
        var publicMethods = query
            .Methods()
            .Where(m => m.Accessibility == "Public")
            .ToList();

        var staticMethods = query
            .Methods()
            .Where(m => m.IsStatic)
            .ToList();

        var constructors = query
            .Methods()
            .Where(m => m.IsConstructor)
            .ToList();

        // Assert
        publicMethods.Should().NotBeEmpty("Should find public methods");
        publicMethods.Should().AllSatisfy(m => 
            m.Accessibility.Should().Be("Public", "All results should be public"));

        if (staticMethods.Any())
        {
            staticMethods.Should().AllSatisfy(m => 
                m.IsStatic.Should().BeTrue("All results should be static"));
        }

        if (constructors.Any())
        {
            constructors.Should().AllSatisfy(m => 
                m.IsConstructor.Should().BeTrue("All results should be constructors"));
        }
    }

    [Fact]
    public void MetadataQuery_ComplexQuery_CombinesMultipleFilters()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var query = new MetadataQuery(analyzer);

        // Act
        var complexResults = query
            .Types()
            .Where(t => t.IsPublic)
            .InNamespace("Reflection.Tests")
            .Where(t => t.TypeKind == "Class")
            .ToList();

        // Assert
        complexResults.Should().AllSatisfy(t =>
        {
            t.IsPublic.Should().BeTrue("Should be public");
            t.Namespace.Should().StartWith("Reflection.Tests", "Should be in correct namespace");
            t.TypeKind.Should().Be("Class", "Should be a class");
        });
    }

    [Fact]
    public void MetadataQuery_AttributeParameterQuery_FindsAttributesWithSpecificValues()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var query = new MetadataQuery(analyzer);

        // Act
        var attributesWithStringValues = query
            .Attributes()
            .Where(a => a.Properties.Values.Any(v => v is string))
            .ToList();

        var attributesWithSpecificTargets = query
            .Attributes()
            .Where(a => a.TargetKind == "Method")
            .ToList();

        // Assert
        if (attributesWithStringValues.Any())
        {
            attributesWithStringValues.Should().AllSatisfy(a =>
                a.Properties.Values.Should().Contain(v => v is string, 
                    "Should have at least one string property value"));
        }

        if (attributesWithSpecificTargets.Any())
        {
            attributesWithSpecificTargets.Should().AllSatisfy(a =>
                a.TargetKind.Should().Be("Method", "Should target methods"));
        }
    }

    [Fact]
    public void MetadataQuery_PerformanceWithLargeResultSet_CompletesReasonably()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var query = new MetadataQuery(analyzer);

        // Act
        var startTime = DateTime.UtcNow;
        var allEntries = query
            .All()
            .ToList();
        var elapsed = DateTime.UtcNow - startTime;

        // Assert
        allEntries.Should().NotBeEmpty("Should find metadata entries");
        elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5), 
            "Query should complete in reasonable time");
    }

    [Fact]
    public void MetadataQuery_EmptyResultHandling_HandlesGracefully()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var query = new MetadataQuery(analyzer);

        // Act
        var nonExistentTypes = query
            .Types()
            .Where(t => t.Name == "ThisTypeDefinitelyDoesNotExist")
            .ToList();

        var nonExistentNamespace = query
            .Types()
            .InNamespace("This.Namespace.Does.Not.Exist")
            .ToList();

        // Assert
        nonExistentTypes.Should().BeEmpty("Should return empty results for non-existent types");
        nonExistentNamespace.Should().BeEmpty("Should return empty results for non-existent namespace");
    }

    [Fact]
    public void MetadataQuery_AccessibilityFiltering_WorksAcrossAllLevels()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        using var publicAnalyzer = new MetadataAnalyzer(testAssemblyPath);
        using var allAnalyzer = new MetadataAnalyzer(testAssemblyPath);

        var publicQuery = new MetadataQuery(publicAnalyzer);
        var allQuery = new MetadataQuery(allAnalyzer);

        // Act
        var publicTypes = publicQuery
            .Types()
            .ToList();

        var allTypes = allQuery
            .Types()
            .ToList();

        // Assert
        publicTypes.Count.Should().BeLessThanOrEqualTo(allTypes.Count, 
            "Public-only should be subset of all types");
        
        if (publicTypes.Any())
        {
            publicTypes.Should().AllSatisfy(t => 
                t.IsPublic.Should().BeTrue("All types from public query should be public"));
        }
    }

    [Fact]
    public void MetadataQuery_ChainedOperations_MaintainCorrectState()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var query = new MetadataQuery(analyzer);

        // Act
        var baseQuery = query.Types().Where(t => t.IsPublic);
        var refinedQuery1 = baseQuery.Where(t => t.TypeKind == "Class");
        var refinedQuery2 = baseQuery.Where(t => t.TypeKind == "Interface");

        var classes = refinedQuery1.ToList();
        var interfaces = refinedQuery2.ToList();

        // Assert
        if (classes.Any())
        {
            classes.Should().AllSatisfy(t =>
            {
                t.IsPublic.Should().BeTrue("Should inherit public filter");
                t.TypeKind.Should().Be("Class", "Should be classes");
            });
        }

        if (interfaces.Any())
        {
            interfaces.Should().AllSatisfy(t =>
            {
                t.IsPublic.Should().BeTrue("Should inherit public filter");
                t.TypeKind.Should().Be("Interface", "Should be interfaces");
            });
        }

        // Classes and interfaces should be mutually exclusive
        var classNames = classes.Select(c => c.FullName).ToHashSet();
        var interfaceNames = interfaces.Select(i => i.FullName).ToHashSet();
        classNames.Should().NotIntersectWith(interfaceNames, 
            "Classes and interfaces should be mutually exclusive");
    }

    [Fact]
    public void MetadataQuery_ErrorHandling_HandlesInvalidQueries()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var query = new MetadataQuery(analyzer);

        // Act & Assert
        // Test null parameter handling
        Action nullNamespaceAct = () => query.Types().InNamespace(null!).ToList();
        nullNamespaceAct.Should().Throw<ArgumentException>("Should reject null namespace");

        Action emptyNamespaceAct = () => query.Types().InNamespace("").ToList();
        emptyNamespaceAct.Should().Throw<ArgumentException>("Should reject empty namespace");

        // Test null attribute name handling
        Action nullAttributeAct = () => query.Types().WithAttribute(null!).ToList();
        nullAttributeAct.Should().Throw<ArgumentException>("Should reject null attribute name");
    }

    [Fact]
    public void MetadataQuery_Dispose_CleansUpCorrectly()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var query = new MetadataQuery(analyzer);

        // Act
        var results = query.Types().Take(5).ToList();
        query.Dispose();

        // Assert
        results.Should().NotBeEmpty("Should get results before disposal");
        
        // After disposal, operations should fail
        Action postDisposeAct = () => query.Types().ToList();
        postDisposeAct.Should().Throw<ObjectDisposedException>("Should fail after disposal");
    }
}
