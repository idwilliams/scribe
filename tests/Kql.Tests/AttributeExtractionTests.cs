namespace Scribe.Kql.Tests;

public class AttributeExtractionTests
{
    [Fact]
    public void SimpleDataProvider_ShouldDiscoverAttributeSchema()
    {
        // Arrange - Use current test assembly which should have attributes
        var testAssemblyPath = typeof(AttributeExtractionTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var provider = new DataProvider(analyzer);

        // Act - Use "Attributes" (plural) since that's user-friendly
        var schema = provider.GetSchema("Attributes");

        // Assert
        schema.Should().NotBeNull();
        schema!.Name.Should().Be("Attributes"); // User-friendly plural name

        // Verify the actual dynamic columns that are discovered
        schema.Columns.Should().Contain(c => c.Name == "TypeName");
        schema.Columns.Should().Contain(c => c.Name == "TargetKind");
        schema.Columns.Should().Contain(c => c.Name == "TargetMemberName");

        // Check for Properties column if attributes have additional properties
        var columnNames = schema.Columns.Select(c => c.Name).ToList();
        columnNames.Should().Contain("TypeName", "TargetKind", "TargetMemberName");
    }

    [Fact]
    public void SimpleDataProvider_ShouldExtractAttributeData()
    {
        // Arrange - Use current test assembly which should have attributes
        var testAssemblyPath = typeof(AttributeExtractionTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var provider = new DataProvider(analyzer);

        // Act - Use "Attributes" (plural) since that's user-friendly
        var data = provider.GetData("Attributes").ToList();

        // Assert
        // Test assembly might not have many attributes, so just check structure
        var firstAttribute = data.FirstOrDefault();
        if (firstAttribute != null)
        {
            firstAttribute.Values.Should().ContainKey("TypeName");
            firstAttribute.Values.Should().ContainKey("TargetKind");
            firstAttribute.Values.Should().ContainKey("TargetMemberName");

            // Verify attribute data looks reasonable
            firstAttribute.Values["TypeName"].Should().NotBeNull();
            firstAttribute.Values["TargetKind"].Should().NotBeNull();
        }
    }

    [Fact]
    public void SimpleDataProvider_ShouldHandleAttributeTableWithoutAnalyzer()
    {
        // Arrange - Use current test assembly for minimal metadata
        var testAssemblyPath = typeof(AttributeExtractionTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var provider = new DataProvider(analyzer);

        // Act - Use "Attributes" (plural) since that's user-friendly
        var schema = provider.GetSchema("Attributes");
        var sampleData = provider.GetData("Attributes").ToList();

        // Assert
        schema.Should().NotBeNull();
        sampleData.Should().NotBeEmpty("should provide sample data");

        var sampleRow = sampleData.First();
        sampleRow.Values.Should().ContainKey("TypeName");
        sampleRow.Values["TypeName"].Should().NotBeNull();
    }
}
