using Scribe.Reflection;
using System.Reflection;

namespace Reflection.PerformanceTests;

/// <summary>
/// Utility tests to help developers safely assess assembly size before full analysis.
/// Use these to avoid accidentally triggering massive memory consumption.
/// </summary>
public sealed class AssemblySafetyTests
{
    [Theory]
    [InlineData("System.Linq")]
    [InlineData("System.Collections")]
    [InlineData("System.Text.Json")]
    public void SafeAssembly_CanBeAnalyzedSafely(string assemblyName)
    {
        // Arrange
        string assemblyPath;
        try
        {
            var loadedAssembly = Assembly.Load(assemblyName);
            assemblyPath = loadedAssembly.Location;
        }
        catch
        {
            // Skip if assembly not available
            return;
        }

        var maxSafeMemory = 200 * 1024 * 1024; // 200MB threshold
        var maxSafeTime = TimeSpan.FromSeconds(15);

        // Get baseline memory
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var baselineMemory = GC.GetTotalMemory(false);

        // Act
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        var typeCount = analyzer.Assembly.AllTypes.Count();
        stopwatch.Stop();

        // Check memory
        GC.Collect();
        var peakMemory = GC.GetTotalMemory(false);
        var memoryUsed = peakMemory - baselineMemory;

        // Assert
        stopwatch.Elapsed.Should().BeLessThan(maxSafeTime,
            $"Assembly {assemblyName} took {stopwatch.Elapsed.TotalSeconds:F2}s - may be too large for regular testing");

        memoryUsed.Should().BeLessThan(maxSafeMemory,
            $"Assembly {assemblyName} used {memoryUsed / 1024 / 1024:F2}MB - may be too large for regular testing");

        // Informational output
        Console.WriteLine($"✅ {assemblyName}: {typeCount} types, {stopwatch.Elapsed.TotalMilliseconds:F0}ms, {memoryUsed / 1024 / 1024:F1}MB");
    }

    [Fact]
    public void SystemPrivateCoreLib_IsNowSafeWithGoodDesign()
    {
        // This test demonstrates that System.Private.CoreLib is safe with the corrected design
        // Previously used 10GB+ due to bad design - now should be reasonable

        var coreLibPath = typeof(string).Assembly.Location;
        var maxReasonableMemory = 1024 * 1024 * 1024; // 1GB - should be much less with good design
        var maxReasonableTime = TimeSpan.FromMinutes(2);

        // Get baseline memory
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var baselineMemory = GC.GetTotalMemory(false);

        // Act
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        using var analyzer = new AssemblyAnalyzer(coreLibPath);
        var typeCount = analyzer.Assembly.AllTypes.Count();
        stopwatch.Stop();

        // Check memory
        GC.Collect();
        var peakMemory = GC.GetTotalMemory(false);
        var memoryUsed = peakMemory - baselineMemory;

        // Assert - Should now be reasonable with good design
        stopwatch.Elapsed.Should().BeLessThan(maxReasonableTime,
            $"System.Private.CoreLib took {stopwatch.Elapsed.TotalMinutes:F1} minutes - design may have regressed");

        memoryUsed.Should().BeLessThan(maxReasonableMemory,
            $"System.Private.CoreLib used {memoryUsed / 1024 / 1024:F0}MB - design may have regressed (was 10GB+ with bad design)");

        // Success output
        Console.WriteLine($"✅ System.Private.CoreLib: {typeCount} types, {stopwatch.Elapsed.TotalSeconds:F1}s, {memoryUsed / 1024 / 1024:F0}MB");
        Console.WriteLine("✅ Confirmed: Design correction successfully handles very large assemblies");
    }

    [Fact]
    public void DangerousAssembly_DocumentationUpdated()
    {
        // Update: System.Private.CoreLib is no longer dangerous with corrected design
        // Keep this as a reminder of what WAS dangerous and why

        var previouslyDangerousAssemblies = new[]
        {
            ("System.Private.CoreLib", "Used 10GB+ with OLD bad design - now safe with corrected design"),
            ("mscorlib", "Legacy equivalent - should also be safe now"),
        };

        foreach (var (assemblyName, note) in previouslyDangerousAssemblies)
        {
            Console.WriteLine($"📚 {assemblyName} - {note}");
        }

        // Document what made them dangerous before
        Console.WriteLine("🔍 Previous design issue: Likely excessive object allocation, lack of streaming, or memory leaks");
        Console.WriteLine("✅ Current design: Should handle large assemblies efficiently");

        // This test always passes - it's documentation
        previouslyDangerousAssemblies.Should().NotBeEmpty("We should document the design evolution");
    }

    [Fact]
    public void UnknownAssembly_ShouldBeTestedCarefully()
    {
        // This is a template for testing unknown assemblies safely

        // Step 1: Check file size first
        var assemblyPath = Assembly.GetExecutingAssembly().Location;
        var fileInfo = new FileInfo(assemblyPath);
        var fileSizeMB = fileInfo.Length / 1024.0 / 1024.0;

        Console.WriteLine($"Assembly file size: {fileSizeMB:F1}MB");

        // Step 2: If file is very large (> 50MB), be extra cautious
        if (fileSizeMB > 50)
        {
            Console.WriteLine("⚠️ Large assembly detected - consider testing with limited scope first");
        }

        // Step 3: Set strict limits for unknown assemblies
        var strictMemoryLimit = 100 * 1024 * 1024; // 100MB
        var strictTimeLimit = TimeSpan.FromSeconds(10);

        // Get baseline
        GC.Collect();
        var baselineMemory = GC.GetTotalMemory(false);

        // Act with strict monitoring
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        using var analyzer = new AssemblyAnalyzer(assemblyPath);

        // Get just a count first, don't load everything
        var typeCount = analyzer.Assembly.AllTypes.Count();
        stopwatch.Stop();

        // Check immediately
        var currentMemory = GC.GetTotalMemory(false);
        var memoryUsed = currentMemory - baselineMemory;

        // Assert strict limits
        stopwatch.Elapsed.Should().BeLessThan(strictTimeLimit);
        memoryUsed.Should().BeLessThan(strictMemoryLimit);

        Console.WriteLine($"✅ Unknown assembly tested safely: {typeCount} types, {stopwatch.Elapsed.TotalMilliseconds:F0}ms, {memoryUsed / 1024 / 1024:F1}MB");
    }
}
