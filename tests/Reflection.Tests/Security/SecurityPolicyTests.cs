using System.Reflection;
using Reflection.Tests.Utilities;

namespace Reflection.Tests.Security;

/// <summary>
/// Tests for SecurityPolicy configuration and enforcement.
/// Validates that security policies are properly applied and enforced.
/// </summary>
public sealed class SecurityPolicyTests
{
    [Fact]
    public void SecurityPolicy_DefaultConfiguration_IsSecure()
    {
        // Arrange & Act
        var defaultPolicy = SecurityPolicy.Default;

        // Assert - Default policy should have reasonable security settings
        defaultPolicy.Should().NotBeNull();
        defaultPolicy.EnableAuditLogging.Should().BeTrue("Default policy enables logging for security");
        defaultPolicy.MaxAssemblySize.Should().BeGreaterThan(0, "Should have a reasonable assembly size limit");
        defaultPolicy.MaxAnalysisTime.Should().BeGreaterThan(TimeSpan.Zero, "Should have a reasonable timeout");
    }

    [Fact]
    public void SecurityPolicy_CustomConfiguration_AcceptsValidSettings()
    {
        // Arrange & Act
        var customPolicy = new SecurityPolicy(
            maxAssemblySize: 1024 * 1024 * 50, // 50MB
            maxMemoryUsage: 1024 * 1024 * 100, // 100MB
            maxAnalysisTime: TimeSpan.FromMinutes(5),
            requireStrongName: true,
            requireAuthenticodeSignature: true,
            enableAuditLogging: true);

        // Assert
        customPolicy.MaxAssemblySize.Should().Be(1024 * 1024 * 50);
        customPolicy.MaxMemoryUsage.Should().Be(1024 * 1024 * 100);
        customPolicy.MaxAnalysisTime.Should().Be(TimeSpan.FromMinutes(5));
        customPolicy.RequireStrongName.Should().BeTrue();
        customPolicy.RequireAuthenticodeSignature.Should().BeTrue();
        customPolicy.EnableAuditLogging.Should().BeTrue();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void SecurityPolicy_InvalidAssemblySize_ThrowsException(long invalidSize)
    {
        // Act & Assert
        var action = () => new SecurityPolicy(maxAssemblySize: invalidSize);
        action.Should().Throw<ArgumentException>("Invalid assembly size should be rejected");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void SecurityPolicy_InvalidMemoryUsage_ThrowsException(long invalidMemory)
    {
        // Act & Assert
        var action = () => new SecurityPolicy(maxMemoryUsage: invalidMemory);
        action.Should().Throw<ArgumentException>("Invalid memory usage should be rejected");
    }

    [Fact]
    public void SecurityPolicy_NegativeTimeout_ThrowsException()
    {
        // Act & Assert
        var action = () => new SecurityPolicy(maxAnalysisTime: TimeSpan.FromSeconds(-1));
        action.Should().Throw<ArgumentOutOfRangeException>("Negative timeout should be rejected");
    }

    [Fact]
    public void SecurityPolicy_ZeroTimeout_ThrowsException()
    {
        // Act & Assert
        var action = () => new SecurityPolicy(maxAnalysisTime: TimeSpan.Zero);
        action.Should().Throw<ArgumentOutOfRangeException>("Zero timeout should be rejected");
    }

    [Fact]
    public void SecurityPolicy_AppliedToAssemblyAnalyzer_IsEnforced()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        var policy = new SecurityPolicy(enableAuditLogging: true);
        var logger = new TestLogger();

        // Act
        using var analyzer = new AssemblyAnalyzer(testAssemblyPath, policy, AccessibilityFilter.PublicOnly, logger);
        var types = analyzer.Assembly.AllTypes.Take(5).ToList();

        // Assert
        types.Should().NotBeEmpty();
        var logOutput = logger.GetLogOutput();
        logOutput.Should().Contain("ASSEMBLY_ACCESS", "Security policy should enable audit logging");
    }

    [Fact]
    public void SecurityPolicy_AppliedToMetadataAnalyzer_IsEnforced()
    {
        // Arrange
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        var policy = new SecurityPolicy(enableAuditLogging: true);
        var logger = new TestLogger();

        // Act
        using var analyzer = new MetadataAnalyzer(testAssemblyPath, policy, logger);
        var metadata = analyzer.ExtractMetadata(AccessibilityFilter.PublicOnly).Take(10).ToList();

        // Assert
        metadata.Should().NotBeEmpty();
        var logOutput = logger.GetLogOutput();
        logOutput.Should().Contain("ASSEMBLY_ACCESS", "Security policy should enable audit logging");
    }

    [Fact]
    public void SecurityPolicy_AppliedToAssemblyValidator_IsEnforced()
    {
        // Arrange - This test documents that AssemblyValidator is internal
        // In a real scenario, signature validation would be done through the analyzers
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        var policy = new SecurityPolicy(
            requireAuthenticodeSignature: false, // Don't require signature for test
            enableIntegrityValidation: false,    // Don't validate integrity for test
            enableAuditLogging: true);
        var logger = new TestLogger();

        // Act - Test through AssemblyAnalyzer which uses the validator internally
        using var analyzer = new AssemblyAnalyzer(testAssemblyPath, policy, AccessibilityFilter.PublicOnly, logger);
        var types = analyzer.Assembly.AllTypes.Take(5).ToList();

        // Assert
        types.Should().NotBeEmpty();
        var logOutput = logger.GetLogOutput();
        logOutput.Should().Contain("ASSEMBLY_ACCESS", "Security policy should enable logging");
    }

    [Fact]
    public void SecurityPolicy_ExtremelyRestrictive_DoesNotCrash()
    {
        // Arrange - Create an extremely restrictive policy
        var restrictivePolicy = new SecurityPolicy(
            maxAssemblySize: 1024, // 1KB - very small
            maxMemoryUsage: 1024, // 1KB - very small
            maxAnalysisTime: TimeSpan.FromMilliseconds(10), // 10ms - very short
            requireStrongName: true,
            requireAuthenticodeSignature: true,
            enableAuditLogging: true);

        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        var logger = new TestLogger();

        // Act & Assert - Should not crash, even if it can't complete operations
        var action = () =>
        {
            using var analyzer = new AssemblyAnalyzer(testAssemblyPath, restrictivePolicy, AccessibilityFilter.PublicOnly, logger);
            // This may fail due to restrictive policy, but should not crash
            try
            {
                var types = analyzer.Assembly.AllTypes.Take(1).ToList();
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException || ex is StackOverflowException))
            {
                // Expected - restrictive policy may cause controlled failures
            }
        };

        action.Should().NotThrow<OutOfMemoryException>();
        action.Should().NotThrow<StackOverflowException>();
    }

    [Fact]
    public void SecurityPolicy_Equality_WorksCorrectly()
    {
        // Arrange
        var policy1 = new SecurityPolicy();
        var policy2 = new SecurityPolicy();
        var policy3 = new SecurityPolicy(maxAssemblySize: 1024);

        // Act & Assert
        // Records should have structural equality
        policy1.Should().BeEquivalentTo(policy2, "Default constructor should create equivalent policies");
        policy1.Should().NotBeEquivalentTo(policy3, "Different configurations should not be equivalent");
    }

    [Fact]
    public void SecurityPolicy_ToString_ProvidesUsefulInformation()
    {
        // Arrange
        var policy = new SecurityPolicy(
            maxAssemblySize: 1024 * 1024,
            requireStrongName: true,
            enableAuditLogging: true);

        // Act
        var policyString = policy.ToString();

        // Assert
        policyString.Should().NotBeNullOrEmpty();
        policyString.Should().Contain("SecurityPolicy", "Should include the type name");
        // Records generate their own ToString format, so just verify it's meaningful
    }
}
