using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Scribe.Kql.Tests;

public class AttributeArgumentResolutionTests
{
    [Fact]
    public void Should_Handle_Constructor_And_Named_Arguments_Like_Runtime()
    {
        // Arrange - Let's see what .NET actually does at runtime
        var type = typeof(TestClassWithMixedAttributes);
        var prop = type.GetProperty(nameof(TestClassWithMixedAttributes.MixedProperty))!;
        var runtimeAttr = prop.GetCustomAttribute<StringLengthAttribute>()!;

        // What should the runtime values be?
        var runtimeMaxLength = runtimeAttr.MaximumLength;
        var runtimeMinLength = runtimeAttr.MinimumLength;
        var runtimeErrorMessage = runtimeAttr.ErrorMessage;

        // Now test our extraction
        var testAssemblyPath = typeof(AttributeArgumentResolutionTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var provider = new DataProvider(analyzer);

        var attributeData = provider.GetData("Attributes")
            .Where(row =>
                row.Values.ContainsKey("TargetMemberName") &&
                row.Values["TargetMemberName"]?.ToString() == nameof(TestClassWithMixedAttributes.MixedProperty) &&
                row.Values.ContainsKey("TypeName") &&
                row.Values["TypeName"]?.ToString()?.Contains("StringLength") == true)
            .FirstOrDefault();

        // Assert
        attributeData.Should().NotBeNull("should find the StringLength attribute");

        // Verify our extraction matches runtime values
        attributeData!.Values.Should().ContainKey("Properties");
        
        if (attributeData!.Values.TryGetValue("Properties", out var props) &&
            props is Dictionary<string, object?> properties)
        {

            // Verify we have some properties extracted
            properties.Should().NotBeEmpty("should extract some attribute properties");

            // The key test: do we have all the properties that exist at runtime?
            properties.Should().ContainKey("ErrorMessage", "should extract the named argument ErrorMessage");

            // Constructor arguments (these are the challenging ones)
            // MaximumLength comes from constructor: StringLengthAttribute(100, ...)
            // MinimumLength comes from named argument: MinimumLength = 5
            
            // NOTE: Constructor parameter names are not currently extracted from metadata.
            // We extract constructor argument values as Arg0, Arg1, etc.
            // TODO: Future enhancement could map constructor arguments to parameter names like "MaximumLength"
            var hasConstructorArg = properties.ContainsKey("Arg0");
            var hasMinLength = properties.ContainsKey("MinimumLength");

            // Verify we extract constructor arguments and named arguments
            hasConstructorArg.Should().BeTrue("Should extract constructor argument as Arg0");
            hasMinLength.Should().BeTrue("Should extract MinimumLength named argument");
            properties.Should().ContainKey("ErrorMessage", "Should extract ErrorMessage named argument");

            // Verify the values match runtime behavior
            if (properties.TryGetValue("Arg0", out var constructorArg))
            {
                constructorArg.Should().Be(runtimeMaxLength, "Constructor argument should match runtime MaximumLength");
            }

            if (properties.TryGetValue("MinimumLength", out var minLength))
            {
                minLength.Should().Be(runtimeMinLength, "MinimumLength should match runtime value");
            }

            if (properties.TryGetValue("ErrorMessage", out var errorMessage))
            {
                errorMessage.Should().Be(runtimeErrorMessage, "ErrorMessage should match runtime value");
            }
        }
    }
}

public class TestClassWithMixedAttributes
{
    // This uses constructor arg (100) + named arguments that may override
    [StringLength(100, MinimumLength = 5, ErrorMessage = "Must be between 5 and 100 characters")]
    public string MixedProperty { get; set; } = "";

    // Another test case
    [Required(ErrorMessage = "This is required")]
    public string RequiredProperty { get; set; } = "";
}
