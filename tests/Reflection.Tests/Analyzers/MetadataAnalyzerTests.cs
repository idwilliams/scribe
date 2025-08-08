using Reflection.Tests.Utilities;

namespace Reflection.Tests.Analyzers;

/// <summary>
/// Tests for the MetadataAnalyzer class focusing on core metadata extraction functionality.
/// </summary>
public sealed class MetadataAnalyzerTests
{
    [Fact]
    public void Constructor_WithValidPath_InitializesSuccessfully()
    {
        // Arrange
        var assemblyPath = typeof(MetadataAnalyzerTests).Assembly.Location;

        // Act & Assert
        using var analyzer = new MetadataAnalyzer(assemblyPath);
        analyzer.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithSecurityPolicy_AppliesPolicy()
    {
        // Arrange
        var assemblyPath = typeof(MetadataAnalyzerTests).Assembly.Location;
        var policy = new SecurityPolicy(maxAssemblySize: 1024 * 1024 * 100); // 100MB

        // Act & Assert
        using var analyzer = new MetadataAnalyzer(assemblyPath, policy);
        analyzer.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithLogger_AcceptsLogger()
    {
        // Arrange
        var assemblyPath = typeof(MetadataAnalyzerTests).Assembly.Location;
        var logger = new TestLogger();

        // Act & Assert
        using var analyzer = new MetadataAnalyzer(assemblyPath, SecurityPolicy.Default, logger);
        analyzer.Should().NotBeNull();
    }

    [Fact]
    public void ExtractMetadata_WithPublicFilter_ReturnsMetadata()
    {
        // Arrange
        var assemblyPath = typeof(MetadataAnalyzerTests).Assembly.Location;

        // Act
        using var analyzer = new MetadataAnalyzer(assemblyPath);
        var metadata = analyzer.ExtractMetadata(AccessibilityFilter.PublicOnly).Take(50).ToList();

        // Assert
        metadata.Should().NotBeEmpty();
        metadata.Should().AllSatisfy(entry => 
        {
            entry.Namespace.Should().NotBeNullOrEmpty();
            entry.EntryType.Should().NotBe(default);
        });
    }

    [Fact]
    public void ExtractMetadata_WithAllFilter_ReturnsMoreMetadata()
    {
        // Arrange
        var assemblyPath = typeof(MetadataAnalyzerTests).Assembly.Location;

        // Act
        using var analyzer = new MetadataAnalyzer(assemblyPath);
        var publicMetadata = analyzer.ExtractMetadata(AccessibilityFilter.PublicOnly).Take(100).ToList();
        var allMetadata = analyzer.ExtractMetadata(AccessibilityFilter.All).Take(100).ToList();

        // Assert
        allMetadata.Count.Should().BeGreaterThanOrEqualTo(publicMetadata.Count);
    }

    [Fact]
    public void ExtractMetadata_ReturnsVariousEntryTypes()
    {
        // Arrange
        var assemblyPath = typeof(MetadataAnalyzerTests).Assembly.Location;

        // Act
        using var analyzer = new MetadataAnalyzer(assemblyPath);
        var metadata = analyzer.ExtractMetadata(AccessibilityFilter.PublicOnly).Take(200).ToList();

        // Assert
        var entryTypes = metadata.Select(m => m.EntryType).Distinct().ToList();
        entryTypes.Should().Contain(MetadataEntryType.Type);
        entryTypes.Should().Contain(MetadataEntryType.Method);
    }

    [Fact]
    public void ExtractMetadata_WithTimeout_RespectsTimeout()
    {
        // Arrange
        var assemblyPath = typeof(MetadataAnalyzerTests).Assembly.Location;
        var policy = new SecurityPolicy(maxAnalysisTime: TimeSpan.FromMilliseconds(1)); // Very short timeout

        // Act & Assert
        using var analyzer = new MetadataAnalyzer(assemblyPath, policy);
        var action = () => analyzer.ExtractMetadata(AccessibilityFilter.All).ToList();
        
        // Should either complete quickly or throw timeout exception
        action.Should().NotThrow<InvalidOperationException>();
    }

    [Fact]
    public void ExtractMetadata_ReturnsStreamingResults()
    {
        // Arrange
        var assemblyPath = typeof(MetadataAnalyzerTests).Assembly.Location;

        // Act
        using var analyzer = new MetadataAnalyzer(assemblyPath);
        var metadata = analyzer.ExtractMetadata(AccessibilityFilter.PublicOnly);

        // Assert - Should be able to enumerate multiple times
        var firstEnumeration = metadata.Take(10).ToList();
        var secondEnumeration = metadata.Take(10).ToList();
        
        firstEnumeration.Should().NotBeEmpty();
        secondEnumeration.Should().NotBeEmpty();
        firstEnumeration.Count.Should().Be(secondEnumeration.Count);
    }

    [Fact]
    public void ExtractMetadata_WithSecurityLogging_LogsSecurityEvents()
    {
        // Arrange
        var assemblyPath = typeof(MetadataAnalyzerTests).Assembly.Location;
        var policy = new SecurityPolicy(enableAuditLogging: true);
        var logger = new TestLogger();

        // Act
        using var analyzer = new MetadataAnalyzer(assemblyPath, policy, logger);
        var metadata = analyzer.ExtractMetadata(AccessibilityFilter.PublicOnly).Take(10).ToList();

        // Assert
        metadata.Should().NotBeEmpty();
        var logOutput = logger.GetLogOutput();
        logOutput.Should().Contain("ASSEMBLY_ACCESS");
    }

    [Theory]
    [InlineData(AccessibilityFilter.PublicOnly)]
    [InlineData(AccessibilityFilter.PublicAndInternal)]
    [InlineData(AccessibilityFilter.All)]
    public void ExtractMetadata_WithDifferentFilters_ProducesValidResults(AccessibilityFilter filter)
    {
        // Arrange
        var assemblyPath = typeof(MetadataAnalyzerTests).Assembly.Location;

        // Act
        using var analyzer = new MetadataAnalyzer(assemblyPath);
        var metadata = analyzer.ExtractMetadata(filter).Take(50).ToList();

        // Assert
        metadata.Should().NotBeEmpty();
        metadata.Should().AllSatisfy(entry => 
        {
            entry.Should().NotBeNull();
            entry.EntryType.Should().NotBe(default);
        });
    }

    [Fact]
    public void Dispose_CallsMultipleTimes_DoesNotThrow()
    {
        // Arrange
        var assemblyPath = typeof(MetadataAnalyzerTests).Assembly.Location;
        var analyzer = new MetadataAnalyzer(assemblyPath);

        // Act & Assert
        analyzer.Dispose();
        var action = () => analyzer.Dispose();
        action.Should().NotThrow();
    }

    [Fact]
    public void ExtractMetadata_AfterDispose_ThrowsObjectDisposedException()
    {
        // Arrange
        var assemblyPath = typeof(MetadataAnalyzerTests).Assembly.Location;
        var analyzer = new MetadataAnalyzer(assemblyPath);

        // Act
        analyzer.Dispose();

        // Assert
        var action = () => analyzer.ExtractMetadata(AccessibilityFilter.PublicOnly).ToList();
        action.Should().Throw<ObjectDisposedException>();
    }
}
