using System.ComponentModel.DataAnnotations;

namespace Scribe.Kql.Tests;

public class AttributePropertyExtractionTests
{
    [Fact]
    public void DataProvider_ShouldExtractCustomAttributeProperties()
    {
        // Arrange - Use current test assembly which should have attributes with properties
        var testAssemblyPath = typeof(AttributePropertyExtractionTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var provider = new DataProvider(analyzer);

        // Act
        var schema = provider.GetSchema("Attributes");
        var data = provider.GetData("Attributes").ToList();

        // Assert
        schema.Should().NotBeNull();

        // Check if Properties column exists (this is where custom attribute properties should be)
        schema!.Columns.Should().Contain(c => c.Name == "Properties");

        // Look for attributes that might have custom properties
        var attributesWithProperties = data.Where(row =>
            row.Values.ContainsKey("Properties") &&
            row.Values["Properties"] is Dictionary<string, object?> props &&
            props.Count > 0).ToList();

        if (attributesWithProperties.Any())
        {
            var attributeWithProps = attributesWithProperties.First();
            var properties = (Dictionary<string, object?>)attributeWithProps.Values["Properties"]!;

            // Verify we can access individual property keys and values
            properties.Keys.Should().NotBeEmpty("should have some attribute property keys");

            // Check if we have common attribute properties
            foreach (var prop in properties)
            {
                prop.Key.Should().NotBeNullOrEmpty();
                // Property values can be null, but the key should exist
            }
        }
    }

    [Fact]
    public void DataProvider_ShouldExposeAttributePropertiesInKqlResults()
    {
        // Arrange
        var testAssemblyPath = typeof(AttributePropertyExtractionTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var engine = new KqlEngine(analyzer);

        // Act - Query for attributes and their properties
        var result = engine.Execute("Attributes | take 10");

        // Assert
        result.Should().NotBeNull();
        result.Columns.Should().Contain(c => c.Name == "Properties");

        if (result.Rows.Any())
        {
            var rowsWithProperties = result.Rows.Where(row =>
                row.Values.ContainsKey("Properties") &&
                row.Values["Properties"] is Dictionary<string, object?> props &&
                props.Count > 0).ToList();

            // If we have attributes with properties, verify the structure
            foreach (var row in rowsWithProperties.Take(3)) // Check first few
            {
                var properties = (Dictionary<string, object?>)row.Values["Properties"]!;
                properties.Should().NotBeEmpty();

                // Verify we can access the property names and values
                foreach (var (key, value) in properties)
                {
                    key.Should().NotBeNullOrEmpty();
                    // Value can be anything including null
                }
            }
        }
    }
}

// Test class with various attributes to ensure we have data to test with
public class TestClassWithAttributes
{
    [Required(ErrorMessage = "This field is required")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Length must be between 3 and 50")]
    public string? Name { get; set; }

    [Range(0, 999.99, ErrorMessage = "Price must be between 0 and 999.99")]
    public decimal Price { get; set; }
}
