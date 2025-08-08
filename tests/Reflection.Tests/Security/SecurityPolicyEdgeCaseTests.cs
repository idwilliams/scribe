using System.Reflection;
using Reflection.Tests.Utilities;

namespace Reflection.Tests.Security;

/// <summary>
/// Tests for SecurityPolicy edge cases and boundary conditions.
/// Improves coverage for security-critical components.
/// </summary>
public sealed class SecurityPolicyEdgeCaseTests
{
    [Fact]
    public void SecurityPolicy_PathTraversalValidation_RejectsInvalidPaths()
    {
        // Arrange
        var strictPolicy = new SecurityPolicy(allowPathTraversal: false);
        
        // Test various path traversal attempts
        var maliciousPaths = new[]
        {
            "../../../etc/passwd",
            "..\\..\\..\\windows\\system32\\cmd.exe",
            "/etc/../../../etc/passwd",
            "C:\\Windows\\..\\..\\sensitive\\file.dll",
            "\\\\network\\share\\..\\..\\sensitive\\assembly.dll"
        };

        foreach (var maliciousPath in maliciousPaths)
        {
            // Act & Assert
            Action act = () => SecurityUtils.ValidateAssemblyPath(maliciousPath, strictPolicy);
            act.Should().Throw<SecurityException>()
                .WithMessage("*path traversal*", $"Should reject path traversal attempt: {maliciousPath}");
        }
    }

    [Fact]
    public void SecurityPolicy_PathTraversalValidation_AllowsValidPaths()
    {
        // Arrange
        var policy = new SecurityPolicy(allowPathTraversal: false);
        var validPaths = new[]
        {
            @"C:\Program Files\MyApp\assembly.dll",
            "/usr/lib/myapp/assembly.dll",
            @".\local\assembly.dll",
            "relative/path/assembly.dll"
        };

        foreach (var validPath in validPaths)
        {
            // Act & Assert
            Action act = () => SecurityUtils.ValidateAssemblyPath(validPath, policy);
            act.Should().NotThrow($"Should allow valid path: {validPath}");
        }
    }

    [Fact]
    public void SecurityPolicy_TimeoutBoundaryConditions_HandledCorrectly()
    {
        // Test very short timeouts
        var shortTimeoutPolicy = new SecurityPolicy(maxAnalysisTime: TimeSpan.FromMilliseconds(1));
        shortTimeoutPolicy.MaxAnalysisTime.Should().Be(TimeSpan.FromMilliseconds(1));

        // Test very long timeouts
        var longTimeoutPolicy = new SecurityPolicy(maxAnalysisTime: TimeSpan.FromDays(1));
        longTimeoutPolicy.MaxAnalysisTime.Should().Be(TimeSpan.FromDays(1));

        // Test zero timeout
        Action zeroTimeoutAct = () => new SecurityPolicy(maxAnalysisTime: TimeSpan.Zero);
        zeroTimeoutAct.Should().Throw<ArgumentOutOfRangeException>();

        // Test negative timeout
        Action negativeTimeoutAct = () => new SecurityPolicy(maxAnalysisTime: TimeSpan.FromSeconds(-1));
        negativeTimeoutAct.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void SecurityPolicy_MemoryLimitBoundaryConditions_ValidatedCorrectly()
    {
        // Test minimum memory limit
        var minMemoryPolicy = new SecurityPolicy(maxMemoryUsage: 1024); // 1KB
        minMemoryPolicy.MaxMemoryUsage.Should().Be(1024);

        // Test maximum reasonable memory limit
        var maxMemoryPolicy = new SecurityPolicy(maxMemoryUsage: 16L * 1024 * 1024 * 1024); // 16GB
        maxMemoryPolicy.MaxMemoryUsage.Should().Be(16L * 1024 * 1024 * 1024);

        // Test zero memory limit
        Action zeroMemoryAct = () => new SecurityPolicy(maxMemoryUsage: 0);
        zeroMemoryAct.Should().Throw<ArgumentOutOfRangeException>();

        // Test negative memory limit
        Action negativeMemoryAct = () => new SecurityPolicy(maxMemoryUsage: -1);
        negativeMemoryAct.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void SecurityPolicy_AssemblySizeLimitBoundaryConditions_ValidatedCorrectly()
    {
        // Test minimum assembly size
        var minSizePolicy = new SecurityPolicy(maxAssemblySize: 1024); // 1KB
        minSizePolicy.MaxAssemblySize.Should().Be(1024);

        // Test large assembly size
        var largeSizePolicy = new SecurityPolicy(maxAssemblySize: 1024L * 1024 * 1024); // 1GB
        largeSizePolicy.MaxAssemblySize.Should().Be(1024L * 1024 * 1024);

        // Test zero assembly size
        Action zeroSizeAct = () => new SecurityPolicy(maxAssemblySize: 0);
        zeroSizeAct.Should().Throw<ArgumentOutOfRangeException>();

        // Test negative assembly size
        Action negativeSizeAct = () => new SecurityPolicy(maxAssemblySize: -1);
        negativeSizeAct.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void SecurityPolicy_StrictConfiguration_HasSecureDefaults()
    {
        // Arrange & Act
        var strictPolicy = SecurityPolicy.Strict;

        // Assert - Strict policy should have the most secure settings
        strictPolicy.RequireStrongName.Should().BeTrue();
        strictPolicy.RequireAuthenticodeSignature.Should().BeTrue();
        strictPolicy.EnableIntegrityValidation.Should().BeTrue();
        strictPolicy.EnableAuditLogging.Should().BeTrue();
        strictPolicy.AllowPathTraversal.Should().BeFalse();
        strictPolicy.MaxMemoryUsage.Should().BeLessThan(2L * 1024 * 1024 * 1024); // Less than 2GB
        strictPolicy.MaxAnalysisTime.Should().BeLessThan(TimeSpan.FromMinutes(5));
        strictPolicy.MaxAssemblySize.Should().BeLessThan(1024L * 1024 * 100); // Less than 100MB
    }

    [Fact]
    public void SecurityPolicy_PermissiveConfiguration_HasRelaxedSettings()
    {
        // Arrange & Act
        var permissivePolicy = SecurityPolicy.Permissive;

        // Assert - Permissive policy should have relaxed but still safe settings
        permissivePolicy.RequireStrongName.Should().BeFalse();
        permissivePolicy.RequireAuthenticodeSignature.Should().BeFalse();
        permissivePolicy.EnableIntegrityValidation.Should().BeTrue(); // Still validate integrity
        permissivePolicy.EnableAuditLogging.Should().BeTrue(); // Still log for security
        permissivePolicy.AllowPathTraversal.Should().BeFalse(); // Never allow this
        permissivePolicy.MaxMemoryUsage.Should().BeGreaterThan(1024L * 1024 * 1024); // More than 1GB
        permissivePolicy.MaxAnalysisTime.Should().BeGreaterThan(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void SecurityPolicy_AuditLoggingConfiguration_AffectsLogging()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        var logger = new TestLogger();

        // Test with audit logging enabled
        var auditPolicy = new SecurityPolicy(enableAuditLogging: true);
        using (var analyzer = new MetadataAnalyzer(testAssemblyPath, auditPolicy, logger))
        {
            var metadata = analyzer.ExtractMetadata().Take(5).ToList();
        }

        var auditOutput = logger.GetLogOutput();
        auditOutput.Should().NotBeEmpty("Should log when audit logging is enabled");
        auditOutput.Should().Contain("ASSEMBLY_ACCESS", "Should log assembly access events");

        // Test with audit logging disabled
        logger.Clear();
        var noAuditPolicy = new SecurityPolicy(enableAuditLogging: false);
        using (var analyzer = new MetadataAnalyzer(testAssemblyPath, noAuditPolicy, logger))
        {
            var metadata = analyzer.ExtractMetadata().Take(5).ToList();
        }

        var noAuditOutput = logger.GetLogOutput();
        noAuditOutput.Should().BeEmpty("Should not log when audit logging is disabled");
    }

    [Fact]
    public void SecurityPolicy_IntegrityValidationConfiguration_AffectsValidation()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;

        // Test with integrity validation enabled (should pass for valid assembly)
        var integrityPolicy = new SecurityPolicy(enableIntegrityValidation: true);
        Action integrityAct = () =>
        {
            using var analyzer = new MetadataAnalyzer(testAssemblyPath, integrityPolicy);
            var metadata = analyzer.ExtractMetadata().Take(1).ToList();
        };
        integrityAct.Should().NotThrow("Valid assembly should pass integrity validation");

        // Test with integrity validation disabled
        var noIntegrityPolicy = new SecurityPolicy(enableIntegrityValidation: false);
        Action noIntegrityAct = () =>
        {
            using var analyzer = new MetadataAnalyzer(testAssemblyPath, noIntegrityPolicy);
            var metadata = analyzer.ExtractMetadata().Take(1).ToList();
        };
        noIntegrityAct.Should().NotThrow("Should skip integrity validation when disabled");
    }

    [Theory]
    [InlineData("", false)] // Empty string
    [InlineData(" ", false)] // Whitespace
    [InlineData("\t\n", false)] // Tabs and newlines
    [InlineData("valid_path.dll", true)] // Valid simple path
    [InlineData(@"C:\Program Files\Test\assembly.dll", true)] // Valid absolute path
    [InlineData("/usr/lib/test/assembly.so", true)] // Valid Unix path
    public void SecurityPolicy_PathValidation_HandlesEdgeCases(string path, bool shouldBeValid)
    {
        // Arrange
        var policy = SecurityPolicy.Default;

        // Act & Assert
        if (shouldBeValid)
        {
            Action act = () => SecurityUtils.ValidateAssemblyPath(path, policy);
            act.Should().NotThrow($"Path should be valid: '{path}'");
        }
        else
        {
            Action act = () => SecurityUtils.ValidateAssemblyPath(path, policy);
            act.Should().Throw<ArgumentException>($"Path should be invalid: '{path}'");
        }
    }
}
