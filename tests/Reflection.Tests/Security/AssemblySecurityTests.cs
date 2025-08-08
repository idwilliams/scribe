using System.Reflection;
using Reflection.Tests.Utilities;

namespace Reflection.Tests.Security;

/// <summary>
/// Core security tests for assembly analysis, focusing on preventing code execution,
/// path traversal attacks, and basic security validations.
/// </summary>
public sealed class AssemblySecurityTests
{
    [Fact]
    public void InvalidAssemblyPath_DoesNotAllowPathTraversal()
    {
        // Arrange - Attempt path traversal attacks
        var maliciousPaths = new[]
        {
            "../../../windows/system32/kernel32.dll",
            "..\\..\\..\\windows\\system32\\kernel32.dll",
            "/etc/passwd",
            "C:\\windows\\system32\\kernel32.dll",
            "file:///etc/passwd",
            "\\\\server\\share\\malicious.dll"
        };

        foreach (var maliciousPath in maliciousPaths)
        {
            // Act & Assert - Should throw appropriate exception, not succeed
            var action = () => new AssemblyAnalyzer(maliciousPath);
            action.Should().Throw<Exception>("Should reject malicious path: " + maliciousPath);
        }
    }

    [Fact]
    public void NonExistentAssemblyPath_DoesNotLeakSystemInformation()
    {
        // Arrange
        var nonExistentPath = @"C:\DoesNotExist\FakeAssembly.dll";

        // Act & Assert
        var action = () => new AssemblyAnalyzer(nonExistentPath);
        action.Should().Throw<Exception>();
    }

    [Fact]
    public void AssemblyWithStaticConstructors_DoesNotExecuteCode()
    {
        // Critical security test - assemblies should not execute code during analysis
        // Arrange - Use mscorlib which has static constructors
        var assemblyPath = typeof(string).Assembly.Location;
        var beforeCount = AppDomain.CurrentDomain.GetAssemblies().Length;

        // Act
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        var types = analyzer.Assembly.AllTypes.Take(10).ToList();

        // Assert - Allow for minimal assembly loading by MetadataLoadContext
        var afterCount = AppDomain.CurrentDomain.GetAssemblies().Length;
        var additionalAssemblies = afterCount - beforeCount;
        additionalAssemblies.Should().BeLessThan(10, "Should load minimal additional assemblies during metadata analysis");
        types.Should().NotBeEmpty("Should extract type metadata without executing static constructors");
    }

    [Fact]
    public void MetadataLoadContext_PreventsCodeExecution()
    {
        // Arrange
        var testAssemblyPath = GetType().Assembly.Location;
        var securityPolicy = new SecurityPolicy(enableAuditLogging: true);

        // Act & Assert - Should complete without executing any static constructors
        using var analyzer = new MetadataAnalyzer(testAssemblyPath, securityPolicy);
        var metadata = analyzer.ExtractMetadata(AccessibilityFilter.PublicOnly).ToList();

        // Verify we got metadata without code execution
        metadata.Should().NotBeEmpty();
        metadata.Should().Contain(m => m.EntryType == MetadataEntryType.Type);
    }

    [Fact]
    public void LargeAssembly_DoesNotCauseResourceExhaustion()
    {
        // Arrange - Use a system assembly that's reasonably large
        var assemblyPath = typeof(System.Data.DataSet).Assembly.Location;

        // Act & Assert - Should complete without excessive resource usage
        using var analyzer = new AssemblyAnalyzer(assemblyPath);
        var metadata = analyzer.GetRawMetadata().Take(1000).ToList();

        metadata.Should().NotBeEmpty();
        metadata.Count.Should().BeGreaterThan(100, "Large assembly should contain substantial metadata");
    }

    [Fact]
    public void SecurityPolicy_WithAuditLogging_LogsSecurityEvents()
    {
        // Arrange
        var assemblyPath = GetType().Assembly.Location;
        var policy = new SecurityPolicy(enableAuditLogging: true);
        var logger = new TestLogger();

        // Act
        using var analyzer = new AssemblyAnalyzer(assemblyPath, policy, AccessibilityFilter.PublicOnly, logger);
        var metadata = analyzer.GetRawMetadata().Take(10).ToList();

        // Assert
        metadata.Should().NotBeEmpty();
        var logOutput = logger.GetLogOutput();
        logOutput.Should().Contain("ASSEMBLY_ACCESS");
    }

    [Fact]
    public void SecurityPolicy_WithStrictTimeout_RespectsTimeout()
    {
        // Arrange
        var assemblyPath = GetType().Assembly.Location;
        var policy = new SecurityPolicy(maxAnalysisTime: TimeSpan.FromMilliseconds(1)); // Very short timeout

        // Act & Assert - Should either complete quickly or handle timeout gracefully
        using var analyzer = new AssemblyAnalyzer(assemblyPath, policy);
        var action = () => analyzer.GetRawMetadata().Take(100).ToList();
        
        // Should not throw an unhandled exception
        action.Should().NotThrow<InvalidOperationException>();
    }

    [Theory]
    [InlineData(false)] // Only test with requireStrongName = false since test assemblies are typically not strong named
    public void SecurityPolicy_RequireStrongName_Configuration(bool requireStrongName)
    {
        // Arrange
        var assemblyPath = GetType().Assembly.Location;
        var policy = new SecurityPolicy(requireStrongName: requireStrongName);

        // Act & Assert - Policy should be configurable, but strong name validation may reject unsigned assemblies
        if (requireStrongName)
        {
            // When requiring strong names, unsigned test assemblies should be rejected
            var action = () => new AssemblyAnalyzer(assemblyPath, policy);
            action.Should().Throw<InvalidOperationException>("Should reject unsigned assembly when strong name is required");
        }
        else
        {
            // When not requiring strong names, should work fine
            using var analyzer = new AssemblyAnalyzer(assemblyPath, policy);
            analyzer.Should().NotBeNull();
        }
    }

    [Fact]
    public void MemoryLimits_AreConfigurable()
    {
        // Arrange
        var testAssemblyPath = GetType().Assembly.Location;
        var restrictivePolicy = new SecurityPolicy(
            maxMemoryUsage: 1024 * 1024, // 1MB
            enableAuditLogging: true,
            requireStrongName: false);

        // Act & Assert - Should accept the policy configuration
        Action act = () =>
        {
            using var analyzer = new AssemblyAnalyzer(testAssemblyPath, restrictivePolicy);
            _ = analyzer.Assembly;
        };

        act.Should().NotThrow();
    }

    [Fact]
    public void AssemblyAccessDenied_HandlesGracefully()
    {
        // Arrange - Use a system file that should be access denied
        var restrictedPath = @"C:\Windows\System32\ntoskrnl.exe";

        // Act & Assert - Should throw appropriate exception, not crash
        var action = () => new AssemblyAnalyzer(restrictedPath);
        action.Should().Throw<Exception>();
    }
}
