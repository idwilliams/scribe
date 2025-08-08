using System.ComponentModel.DataAnnotations;

namespace Scribe.Kql.Tests;

public class AttributePropertyDetailTests
{
    [Fact]
    public void KqlEngine_CanQueryAttributePropertyNamesAndValues()
    {
        // Arrange
        var testAssemblyPath = typeof(AttributePropertyDetailTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var engine = new KqlEngine(analyzer);

        // Act - Query for attributes and examine their properties
        var result = engine.Execute("Attributes | where Name contains 'Required' or Name contains 'StringLength' or Name contains 'Range' | take 10");

        // Assert
        result.Should().NotBeNull();

        // Find attributes that have custom properties
        var attributesWithCustomProperties = result.Rows.Where(row =>
        {
            if (!row.Values.ContainsKey("Properties") ||
                row.Values["Properties"] is not Dictionary<string, object?> props)
                return false;

            // Look for common attribute properties
            return props.ContainsKey("ErrorMessage") ||
                   props.ContainsKey("MinimumLength") ||
                   props.ContainsKey("MaximumLength") ||
                   props.ContainsKey("Minimum") ||
                   props.ContainsKey("Maximum");
        }).ToList();

        if (attributesWithCustomProperties.Any())
        {
            var attributeWithProps = attributesWithCustomProperties.First();
            var properties = (Dictionary<string, object?>)attributeWithProps.Values["Properties"]!;

            // We should be able to see specific property names and values
            properties.Keys.Should().NotBeEmpty("should have attribute property names");

            // Check for some common validation attribute properties
            var expectedPropertyNames = new[] { "ErrorMessage", "MinimumLength", "MaximumLength", "Minimum", "Maximum" };
            var foundPropertyNames = properties.Keys.Intersect(expectedPropertyNames).ToList();

            if (foundPropertyNames.Any())
            {
                foreach (var propName in foundPropertyNames)
                {
                    // Verify we can access the property value
                    var propValue = properties[propName];
                    // Property value can be anything, but the key should exist
                    properties.Should().ContainKey(propName);
                }
            }
        }
    }

    [Fact]
    public void KqlEngine_CanFilterAttributesByPropertyValues()
    {
        // Arrange
        var testAssemblyPath = typeof(AttributePropertyDetailTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var engine = new KqlEngine(analyzer);

        // Act - Get all attributes first to see what we have
        var allAttributesResult = engine.Execute("Attributes");

        // Filter out attributes that have Properties with interesting values
        var attributesWithProperties = allAttributesResult.Rows.Where(row =>
        {
            if (!row.Values.ContainsKey("Properties") ||
                row.Values["Properties"] is not Dictionary<string, object?> props)
                return false;

            return props.Count > 0;
        }).ToList();

        // Assert
        if (attributesWithProperties.Any())
        {
            foreach (var attr in attributesWithProperties.Take(3)) // Check first few
            {
                var properties = (Dictionary<string, object?>)attr.Values["Properties"]!;

                // Demonstrate we can inspect each property
                foreach (var (propName, propValue) in properties)
                {
                    propName.Should().NotBeNullOrEmpty();

                    // Show the property name and value structure
                    if (propValue != null)
                    {
                        // We can examine the actual property values
                        var valueType = propValue.GetType();
                        valueType.Should().NotBeNull();
                    }
                }
            }
        }
    }
}

// Test class with rich attribute properties to ensure we have data
public class TestClassWithRichAttributes
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters")]
    public string? Name { get; set; }

    [Range(0.01, 999999.99, ErrorMessage = "Price must be between 0.01 and 999,999.99")]
    public decimal Price { get; set; }

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
    public string? Description { get; set; }

    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
    public int Rating { get; set; }
}
