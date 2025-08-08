using Reflection.Tests.Utilities;

namespace Reflection.Tests.Query;

/// <summary>
/// Tests for the MetadataQuery static class extension methods.
/// </summary>
public sealed class MetadataQueryTests
{
    private readonly IList<MetadataEntry> _sampleEntries;

    public MetadataQueryTests()
    {
        _sampleEntries = CreateSampleMetadata();
    }

    [Fact]
    public void OfType_WithExistingType_ReturnsMatchingEntries()
    {
        // Act
        var result = _sampleEntries.OfType(MetadataEntryType.Property).ToList();

        // Assert
        result.Should().HaveCount(4); // 2 properties for each of 2 types
        result.Should().OnlyContain(e => e.EntryType == MetadataEntryType.Property);
    }

    [Fact]
    public void OfType_WithNonExistentType_ReturnsEmpty()
    {
        // Arrange
        var entries = new List<MetadataEntry>
        {
            MetadataEntryFactory.CreateTypeEntry()
        };

        // Act
        var result = entries.OfType(MetadataEntryType.Attribute).ToList();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void InNamespace_WithExistingNamespace_ReturnsMatchingEntries()
    {
        // Act
        var result = _sampleEntries.InNamespace("Test.Namespace1").ToList();

        // Assert
        result.Should().HaveCount(5); // 1 type + 2 properties + 2 methods
        result.Should().OnlyContain(e => e.Namespace == "Test.Namespace1");
    }

    [Fact]
    public void InNamespace_WithNonExistentNamespace_ReturnsEmpty()
    {
        // Act
        var result = _sampleEntries.InNamespace("NonExistent.Namespace").ToList();

        // Assert
        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData("TestType1", 5)] // type + 2 properties + 2 methods
    [InlineData("TestType2", 5)] // type + 2 properties + 2 methods  
    [InlineData("NonExistentType", 0)]
    public void WithTypeName_WithTypeName_ReturnsExpectedCount(string typeName, int expectedCount)
    {
        // Act
        var result = _sampleEntries.WithTypeName(typeName).ToList();

        // Assert
        result.Should().HaveCount(expectedCount);
        if (expectedCount > 0)
        {
            result.Should().OnlyContain(e => e.TypeName.Contains(typeName, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Theory]
    [InlineData("Property1", 2)] // One in each type
    [InlineData("Method2", 2)]   // One in each type
    [InlineData("NonExistentMember", 0)]
    public void WithMemberName_WithMemberNamePattern_ReturnsExpectedCount(string pattern, int expectedCount)
    {
        // Act
        var result = _sampleEntries.WithMemberName(pattern).ToList();

        // Assert
        result.Should().HaveCount(expectedCount);
        if (expectedCount > 0)
        {
            result.Should().OnlyContain(e => e.MemberName != null && e.MemberName.Contains(pattern, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void WithMemberName_CaseInsensitive_ReturnsMatchingEntries()
    {
        // Act
        var result = _sampleEntries.WithMemberName("property1").ToList();

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(e => e.MemberName != null && e.MemberName.Contains("Property1", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void WithProperty_WithExistingProperty_ReturnsMatchingEntries()
    {
        // Act
        var result = _sampleEntries.WithProperty(nameof(TypeNode.IsPublic)).ToList();

        // Assert
        result.Should().HaveCount(2); // Both types have IsPublic property
        result.Should().OnlyContain(e => e.HasProperty(nameof(TypeNode.IsPublic)));
    }

    [Fact]
    public void WithProperty_WithNonExistentProperty_ReturnsEmpty()
    {
        // Act
        var result = _sampleEntries.WithProperty("NonExistentProperty").ToList();

        // Assert
        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData(nameof(TypeNode.IsPublic), true, 2)]  // Both types are public
    [InlineData(nameof(TypeNode.IsAbstract), false, 2)] // Both types are not abstract
    [InlineData(nameof(TypeNode.IsSealed), true, 0)]    // No types are sealed
    public void WithPropertyValue_WithPropertyAndValue_ReturnsExpectedCount(string propertyName, object expectedValue, int expectedCount)
    {
        // Act
        var result = _sampleEntries.WithPropertyValue(propertyName, expectedValue).ToList();

        // Assert
        result.Should().HaveCount(expectedCount);
    }

    [Fact]
    public void GroupByProperty_GroupsByProperty()
    {
        // Act
        var result = _sampleEntries.GroupByProperty<string>(nameof(TypeNode.TypeKind)).ToList();

        // Assert
        result.Should().HaveCount(1); // All are "Class"
        var group = result.First();
        group.Key.Should().Be("Class");
        group.Should().HaveCount(2); // Two types
    }

    [Fact]
    public void ChainedQueries_WorkCorrectly()
    {
        // Act
        var result = _sampleEntries
            .OfType(MetadataEntryType.Property)
            .InNamespace("Test.Namespace1")
            .WithMemberName("Property1")
            .ToList();

        // Assert
        result.Should().HaveCount(1);
        var entry = result.First();
        entry.EntryType.Should().Be(MetadataEntryType.Property);
        entry.Namespace.Should().Be("Test.Namespace1");
        entry.MemberName.Should().Be("Property1");
    }

    private static IList<MetadataEntry> CreateSampleMetadata()
    {
        var entries = new List<MetadataEntry>();

        // Create two types in different namespaces
        var type1Entries = MetadataEntryFactory.CreateCompleteTypeMetadata(
            "TestType1",
            "Test.Namespace1",
            ["Property1", "Property2"],
            ["Method1", "Method2"]);

        var type2Entries = MetadataEntryFactory.CreateCompleteTypeMetadata(
            "TestType2",
            "Test.Namespace2",
            ["Property1", "Property2"],
            ["Method1", "Method2"]);

        entries.AddRange(type1Entries);
        entries.AddRange(type2Entries);

        return entries;
    }
}
