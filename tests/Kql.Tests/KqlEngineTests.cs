namespace Scribe.Kql.Tests;

public class KqlEngineTests
{
    [Fact]
    public void KqlEngine_ShouldExecuteBasicQuery()
    {
        // Arrange
        var testAssemblyPath = typeof(KqlEngineTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var engine = new KqlEngine(analyzer);

        // Act
        var result = engine.Execute("Type | take 1");

        // Assert
        result.Should().NotBeNull();
        result.Rows.Should().NotBeNull();
        result.Columns.Should().NotBeNull();
    }

    [Fact]
    public void KqlEngine_ShouldExecuteAdvancedQuery()
    {
        // Arrange
        var testAssemblyPath = typeof(KqlEngineTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var engine = new KqlEngine(analyzer);

        // Act
        var result = engine.Execute("Type | where TypeName contains \"Test\" | take 5");

        // Assert
        result.Should().NotBeNull();
        result.Rows.Should().NotBeNull();
        result.Columns.Should().NotBeNull();
    }

    [Fact]
    public void KqlEngine_ShouldHandleProjections()
    {
        // Arrange
        var testAssemblyPath = typeof(KqlEngineTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var engine = new KqlEngine(analyzer);

        // Act
        var result = engine.Execute("Type | project TypeName, Namespace | take 3");

        // Assert
        result.Should().NotBeNull();
        result.Rows.Should().NotBeNull();
        result.Rows.Should().HaveCountLessOrEqualTo(3);
        result.Columns.Should().NotBeNull();
    }

    [Fact]
    public void KqlEngine_ShouldHandleComplexQueries()
    {
        // Arrange
        var testAssemblyPath = typeof(KqlEngineTests).Assembly.Location;
        using var analyzer = new MetadataAnalyzer(testAssemblyPath);
        var engine = new KqlEngine(analyzer);

        // Act
        var result = engine.Execute("Type | where TypeName != \"\" | project TypeName | distinct TypeName | count");

        // Assert
        result.Should().NotBeNull();
        result.Rows.Should().NotBeNull();
        result.Columns.Should().NotBeNull();
    }
}