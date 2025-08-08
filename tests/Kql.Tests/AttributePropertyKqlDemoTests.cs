using System.ComponentModel.DataAnnotations;
using Xunit.Abstractions;

namespace Scribe.Kql.Tests;

public class AttributePropertyKqlDemoTests
{
    private readonly ITestOutputHelper _output;

    public AttributePropertyKqlDemoTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void DemonstrateAttributePropertyExtraction()
    {
        // Arrange
        var testAssemblyPath = typeof(AttributePropertyKqlDemoTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var engine = new KqlEngine(analyzer);

        // Act - Query for all attributes with their properties
        var result = engine.Execute("Attributes | take 20");

        // Demonstrate accessing attribute properties
        _output.WriteLine("=== Attribute Property Extraction Demo ===");
        _output.WriteLine($"Found {result.Rows.Count} attributes");
        _output.WriteLine("");

        foreach (var row in result.Rows)
        {
            var attributeName = row.Values["TypeName"]?.ToString() ?? "Unknown";
            var typeName = row.Values["TypeName"]?.ToString() ?? "Unknown";
            var memberName = row.Values["TargetMemberName"]?.ToString();

            _output.WriteLine($"Attribute: {attributeName}");
            _output.WriteLine($"  Applied to: {typeName}" + (memberName != null ? $".{memberName}" : ""));

            // Check if this attribute has custom properties
            if (row.Values.ContainsKey("Properties") &&
                row.Values["Properties"] is Dictionary<string, object?> properties &&
                properties.Count > 0)
            {
                _output.WriteLine("  Custom Properties:");
                foreach (var (propName, propValue) in properties)
                {
                    var valueDisplay = propValue switch
                    {
                        null => "null",
                        string s => $"\"{s}\"",
                        _ => propValue.ToString()
                    };
                    _output.WriteLine($"    {propName} = {valueDisplay}");
                }
            }
            else
            {
                _output.WriteLine("  No custom properties");
            }
            _output.WriteLine("");
        }

        // Assert that we can access the data structure correctly
        result.Should().NotBeNull();
        result.Columns.Should().Contain(c => c.Name == "Properties");
    }

    [Fact]
    public void QuerySpecificAttributePropertyValues()
    {
        // Arrange
        var testAssemblyPath = typeof(AttributePropertyKqlDemoTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var provider = new DataProvider(analyzer);

        // Act - Get attribute data
        var attributeData = provider.GetData("Attributes").ToList();

        // Demonstrate finding attributes with specific property values
        _output.WriteLine("=== Finding Attributes with Specific Properties ===");

        var attributesWithErrorMessages = attributeData.Where(row =>
        {
            if (!row.Values.ContainsKey("Properties") ||
                row.Values["Properties"] is not Dictionary<string, object?> props)
                return false;

            return props.ContainsKey("ErrorMessage") && props["ErrorMessage"] != null;
        }).ToList();

        _output.WriteLine($"Found {attributesWithErrorMessages.Count} attributes with ErrorMessage property:");

        foreach (var attr in attributesWithErrorMessages)
        {
            var attributeName = attr.Values["TypeName"]?.ToString() ?? "Unknown";
            var properties = (Dictionary<string, object?>)attr.Values["Properties"]!;
            var errorMessage = properties["ErrorMessage"]?.ToString();

            _output.WriteLine($"  {attributeName}: \"{errorMessage}\"");
        }

        // Assert
        attributeData.Should().NotBeEmpty();
    }

    [Fact]
    public void AnswerUserQuestion_ExtractCustomAttributePropertiesInKql()
    {
        // This test directly answers the user's question:
        // "if the attribute has a custom property set name or error message 
        //  are we able to extract those and tell what is the property name and value in the KQL?"

        // Arrange
        var testAssemblyPath = typeof(AttributePropertyKqlDemoTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var engine = new KqlEngine(analyzer);

        // Act - Use KQL to find attributes with custom properties
        var result = engine.Execute("Attributes");

        // Extract and examine custom properties
        var customPropertyResults = new List<(string AttributeName, string PropertyName, object? PropertyValue)>();

        foreach (var row in result.Rows)
        {
            if (row.Values.ContainsKey("Properties") &&
                row.Values["Properties"] is Dictionary<string, object?> properties)
            {
                var attributeName = row.Values["TypeName"]?.ToString() ?? "Unknown";

                foreach (var (propName, propValue) in properties)
                {
                    customPropertyResults.Add((attributeName, propName, propValue));
                }
            }
        }

        // Assert and demonstrate
        _output.WriteLine("=== ANSWER: Yes, we can extract custom attribute properties! ===");
        _output.WriteLine($"Found {customPropertyResults.Count} custom attribute properties:");
        _output.WriteLine("");

        foreach (var (attrName, propName, propValue) in customPropertyResults.Take(10))
        {
            _output.WriteLine($"Attribute: {attrName}");
            _output.WriteLine($"  Property Name: {propName}");
            _output.WriteLine($"  Property Value: {propValue}");
            _output.WriteLine("");
        }

        // The answer is YES - we can extract custom attribute properties
        customPropertyResults.Should().NotBeEmpty("We should be able to extract custom attribute properties");

        // We can access both property names and values
        customPropertyResults.Should().Contain(
            item => !string.IsNullOrEmpty(item.PropertyName),
            "Property names should be accessible"
        );
    }
}

// Demo class with rich attributes for testing
public class DemoClassWithCustomAttributeProperties
{
    [Required(ErrorMessage = "Product name is required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Product name must be between 2 and 100 characters")]
    public string? ProductName { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than 0")]
    [Display(Name = "Product Price", Description = "The selling price of the product")]
    public decimal Price { get; set; }

    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
    [Display(Name = "Product Description")]
    public string? Description { get; set; }
}
