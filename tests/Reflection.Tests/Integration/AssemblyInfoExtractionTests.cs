using System.Reflection;

namespace Reflection.Tests.Integration;

public sealed class AssemblyInfoExtractionTests
{
    [Fact]
    public void AssemblyAnalyzer_ShouldExtractRealAssemblyInformation()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        var expectedAssemblyName = AssemblyName.GetAssemblyName(testAssemblyPath);

        // Act
        using var analyzer = new AssemblyAnalyzer(testAssemblyPath);
        var assembly = analyzer.Assembly;

        // Assert
        assembly.Name.Should().Be(expectedAssemblyName.Name);
        assembly.FullName.Should().Be(expectedAssemblyName.FullName);
        assembly.Name.Should().NotBe("Analyzed Assembly"); // Should not be hardcoded
        assembly.FullName.Should().NotBe("Analyzed Assembly, Version=1.0.0.0"); // Should not be hardcoded

        // Should contain actual content
        assembly.Namespaces.Should().NotBeEmpty();
        assembly.AllTypes.Should().NotBeEmpty();
    }

    [Fact]
    public void AssemblyAnalyzer_ShouldHandleFallbackForInvalidAssembly()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile, "Not an assembly");

            // Act & Assert - This should fail at assembly loading, not at name extraction
            var action = () => new AssemblyAnalyzer(tempFile);
            action.Should().Throw<Exception>();
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }
}
