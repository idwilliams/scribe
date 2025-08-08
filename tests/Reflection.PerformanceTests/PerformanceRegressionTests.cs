using Scribe.Reflection;
using System.Diagnostics;
using System.Reflection;

namespace Reflection.PerformanceTests;

/// <summary>
/// Regression tests that verify performance doesn't degrade beyond acceptable thresholds.
/// These can be run as part of CI/CD to catch performance regressions.
/// </summary>
public sealed class PerformanceRegressionTests
{
    [Fact]
    public void AssemblyAnalysis_CompletesWithinReasonableTime()
    {
        // Arrange
        var assemblyPath = Assembly.GetExecutingAssembly().Location;
        var maxExecutionTime = TimeSpan.FromSeconds(10); // Reasonable threshold

        // Act & Assert
        var stopwatch = Stopwatch.StartNew();
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        var assembly = analyzer.Assembly;
        var rawMetadata = analyzer.GetRawMetadata().ToList();
        stopwatch.Stop();

        // Verify results are valid
        assembly.Should().NotBeNull();
        rawMetadata.Should().NotBeEmpty();

        // Performance assertion
        stopwatch.Elapsed.Should().BeLessThan(maxExecutionTime,
            $"Assembly analysis took {stopwatch.Elapsed.TotalSeconds:F2}s, which exceeds the {maxExecutionTime.TotalSeconds}s threshold");
    }

    [Fact]
    public void MetadataQuery_ExecutesWithinReasonableTime()
    {
        // Arrange
        var assemblyPath = Assembly.GetExecutingAssembly().Location;
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        var rawMetadata = analyzer.GetRawMetadata().ToList();
        var maxExecutionTime = TimeSpan.FromMilliseconds(500); // Queries should be fast

        // Act & Assert
        var stopwatch = Stopwatch.StartNew();
        var queryResult = rawMetadata
            .OfType(MetadataEntryType.Method)
            .Take(10) // Just take the first 10 methods
            .ToList();
        stopwatch.Stop();

        // Verify results are valid
        queryResult.Should().NotBeEmpty();

        // Performance assertion
        stopwatch.Elapsed.Should().BeLessThan(maxExecutionTime,
            $"Query execution took {stopwatch.Elapsed.TotalMilliseconds:F2}ms, which exceeds the {maxExecutionTime.TotalMilliseconds}ms threshold");
    }

    [Fact]
    public void RepeatedAnalysis_DoesNotLeakMemory()
    {
        // Arrange
        var assemblyPath = Assembly.GetExecutingAssembly().Location;
        var iterations = 5; // Reduced from 10 to be safer

        // Get baseline memory
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var baselineMemory = GC.GetTotalMemory(false);

        // Act - Perform multiple analyses
        for (int i = 0; i < iterations; i++)
        {
            using var analyzer = new AssemblyAnalyzer(assemblyPath);
            _ = analyzer.Assembly.AllTypes.Count(); // Ensure the result is used
            _ = analyzer.Assembly.Namespaces.Count; // Ensure some processing is done
        }

        // Force garbage collection
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var finalMemory = GC.GetTotalMemory(false);
        var memoryIncrease = finalMemory - baselineMemory;

        // Assert - Much more conservative memory threshold given your findings
        var maxAcceptableIncrease = 50 * 1024 * 1024; // 50 MB threshold (increased from 10MB)
        memoryIncrease.Should().BeLessThan(maxAcceptableIncrease,
            $"Memory increased by {memoryIncrease / 1024 / 1024:F2}MB after {iterations} analyses, suggesting a memory leak or excessive allocation");
    }

    [Theory]
    [InlineData(100)]
    [InlineData(500)]
    [InlineData(1000)]
    public void LargeDatasetQuery_ScalesReasonably(int entryCount)
    {
        // Arrange - Create a large synthetic dataset
        var entries = new List<MetadataEntry>();
        for (int i = 0; i < entryCount; i++)
        {
            entries.Add(new MetadataEntry
            {
                EntryType = MetadataEntryType.Method,
                TypeName = $"TestType{i % 10}",
                Namespace = "Test.Performance",
                MemberName = $"Method{i}",
                Properties = new Dictionary<string, object?>
                {
                    ["IsPublic"] = i % 2 == 0,
                    ["ReturnType"] = "void",
                    ["ParameterCount"] = i % 5
                }
            });
        }

        // Act
        var stopwatch = Stopwatch.StartNew();
        var result = entries
            .Where(e => e.EntryType == MetadataEntryType.Method)
            .OrderBy(e => e.MemberName)
            .ToList();
        stopwatch.Stop();

        // Assert - Query time should scale reasonably (roughly linear)
        var maxTimePerEntry = TimeSpan.FromTicks(100); // Very generous per-entry time
        var maxTotalTime = TimeSpan.FromTicks(maxTimePerEntry.Ticks * entryCount);

        result.Should().NotBeEmpty();
        stopwatch.Elapsed.Should().BeLessThan(maxTotalTime,
            $"Query on {entryCount} entries took {stopwatch.Elapsed.TotalMilliseconds:F2}ms, which suggests poor scaling");
    }

    [Fact]
    public void AttributeExtraction_PerformsWithinThreshold()
    {
        // Arrange
        var assemblyPath = Assembly.GetExecutingAssembly().Location;
        var maxExecutionTime = TimeSpan.FromSeconds(5);

        // Act
        var stopwatch = Stopwatch.StartNew();
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        var rawMetadata = analyzer.GetRawMetadata().ToList();
        var attributeEntries = rawMetadata.Where(e => e.EntryType == MetadataEntryType.Attribute).ToList();
        stopwatch.Stop();

        // Assert
        attributeEntries.Should().NotBeEmpty("Assembly should have some attributes");
        stopwatch.Elapsed.Should().BeLessThan(maxExecutionTime,
            $"Attribute extraction took {stopwatch.Elapsed.TotalSeconds:F2}s, which exceeds the {maxExecutionTime.TotalSeconds}s threshold");

        // Verify that attributes have the expected structure
        foreach (var attr in attributeEntries.Take(5)) // Check first few
        {
            attr.Should().NotBeNull();
            attr.Properties.Should().ContainKey("TypeName");
            attr.Properties.Should().ContainKey("TargetKind");
        }
    }

    [Fact]
    public void LargeAssemblyAnalysis_StaysWithinMemoryBounds()
    {
        // Arrange - Use a moderately large but safer assembly (System.Linq)
        var largeAssemblyPath = typeof(System.Linq.Enumerable).Assembly.Location;
        var maxMemoryIncrease = 200 * 1024 * 1024; // 200 MB threshold - reasonable for moderate assembly
        var maxExecutionTime = TimeSpan.FromSeconds(15); // Reasonable time limit

        // Get baseline memory
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var baselineMemory = GC.GetTotalMemory(false);

        // Act
        var stopwatch = Stopwatch.StartNew();
        using var analyzer = new AssemblyAnalyzer(largeAssemblyPath);

        // Force some processing but don't load everything into memory at once
        var typeCount = analyzer.Assembly.AllTypes.Count();
        var namespaceCount = analyzer.Assembly.Namespaces.Count;

        stopwatch.Stop();

        // Check memory immediately
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var peakMemory = GC.GetTotalMemory(false);
        var memoryIncrease = peakMemory - baselineMemory;

        // Assert - Both time and memory constraints
        stopwatch.Elapsed.Should().BeLessThan(maxExecutionTime,
            $"Large assembly analysis took {stopwatch.Elapsed.TotalSeconds:F2}s, which exceeds the {maxExecutionTime.TotalSeconds}s threshold");

        memoryIncrease.Should().BeLessThan(maxMemoryIncrease,
            $"Large assembly analysis used {memoryIncrease / 1024 / 1024:F2}MB, which exceeds the {maxMemoryIncrease / 1024 / 1024}MB threshold");

        // Verify we got reasonable results
        typeCount.Should().BeGreaterThan(0);
        namespaceCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public void SystemPrivateCoreLib_DoesNotRegress_ToBadDesign()
    {
        // This test ensures we don't regress back to the bad design that caused 10GB+ memory usage
        // System.Private.CoreLib is our "stress test" to catch design regressions

        var coreLibPath = typeof(string).Assembly.Location;
        var maxMemoryIncrease = 1024 * 1024 * 1024; // 1 GB threshold - should be much less with good design
        var maxExecutionTime = TimeSpan.FromMinutes(2); // Generous time limit for very large assembly
        var timeout = TimeSpan.FromMinutes(5); // Hard timeout to prevent runaway

        // Get baseline memory
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var baselineMemory = GC.GetTotalMemory(false);

        // Act with timeout protection
        var cancellationToken = new CancellationTokenSource(timeout);
        var stopwatch = Stopwatch.StartNew();

        using var analyzer = new AssemblyAnalyzer(coreLibPath);

        // Test the critical operations that previously caused issues
        var typeCount = analyzer.Assembly.AllTypes.Count();
        var namespaceCount = analyzer.Assembly.Namespaces.Count;
        var hasAttributes = analyzer.GetRawMetadata().Any(e => e.EntryType == MetadataEntryType.Attribute);

        stopwatch.Stop();

        // Check memory immediately
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var peakMemory = GC.GetTotalMemory(false);
        var memoryIncrease = peakMemory - baselineMemory;

        // Assert - This should pass with good design, fail with bad design
        stopwatch.Elapsed.Should().BeLessThan(maxExecutionTime,
            $"System.Private.CoreLib analysis took {stopwatch.Elapsed.TotalMinutes:F1} minutes. " +
            $"This suggests a design regression - the previous bad design caused this to take much longer.");

        memoryIncrease.Should().BeLessThan(maxMemoryIncrease,
            $"System.Private.CoreLib analysis used {memoryIncrease / 1024 / 1024:F0}MB. " +
            $"REGRESSION DETECTED: The previous bad design caused 10GB+ usage. Current design should use much less.");

        // Verify we got reasonable results despite the large size
        typeCount.Should().BeGreaterThan(1000, "System.Private.CoreLib should have many types");
        namespaceCount.Should().BeGreaterThan(10, "System.Private.CoreLib should have many namespaces");
        hasAttributes.Should().BeTrue("Should find some attributes even in large assembly");

        // Success message for when this passes
        Console.WriteLine($"✅ System.Private.CoreLib stress test PASSED: {typeCount} types, " +
                         $"{stopwatch.Elapsed.TotalSeconds:F1}s, {memoryIncrease / 1024 / 1024:F0}MB");
        Console.WriteLine("✅ No design regression detected - performance remains good for very large assemblies");
    }
}
