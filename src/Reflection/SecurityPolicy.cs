namespace Scribe.Reflection;

/// <summary>
/// Security policy configuration for the Reflection library.
/// </summary>
/// <param name="maxAnalysisTime">Maximum time allowed for assembly analysis operations.</param>
/// <param name="maxMemoryUsage">Maximum memory allowed for analysis operations.</param>
/// <param name="maxAssemblySize">Maximum allowed assembly file size in bytes.</param>
/// <param name="requireStrongName">Whether strong name validation is required.</param>
/// <param name="requireAuthenticodeSignature">Whether Authenticode signature validation is required.</param>
/// <param name="enableIntegrityValidation">Whether assembly integrity validation is enabled.</param>
/// <param name="enableAuditLogging">Whether security audit logging is enabled.</param>
/// <param name="allowPathTraversal">Whether to allow loading assemblies with path traversal patterns.</param>
public sealed class SecurityPolicy(
    TimeSpan? maxAnalysisTime = null,
    long? maxMemoryUsage = null,
    long? maxAssemblySize = null,
    bool requireStrongName = false,
    bool requireAuthenticodeSignature = false,
    bool enableIntegrityValidation = true,
    bool enableAuditLogging = true,
    bool allowPathTraversal = false)
{
    /// <summary>
    /// Gets the maximum time allowed for assembly analysis operations.
    /// Default is 5 minutes.
    /// </summary>
    public TimeSpan MaxAnalysisTime { get; init; } =
        maxAnalysisTime is { } time && time > TimeSpan.Zero ? time :
        maxAnalysisTime is null ? TimeSpan.FromMinutes(5) :
        throw new ArgumentOutOfRangeException(nameof(maxAnalysisTime), "Must be positive");

    /// <summary>
    /// Gets the maximum memory allowed for analysis operations.
    /// Default is 1 GB.
    /// </summary>
    public long MaxMemoryUsage { get; init; } =
        maxMemoryUsage is { } memory && memory > 0 ? memory :
        maxMemoryUsage is null ? 1024L * 1024 * 1024 : // 1 GB
        throw new ArgumentOutOfRangeException(nameof(maxMemoryUsage), "Must be positive");

    /// <summary>
    /// Gets the maximum allowed assembly file size in bytes.
    /// Default is 500 MB.
    /// </summary>
    public long MaxAssemblySize { get; init; } =
        maxAssemblySize is { } size && size > 0 ? size :
        maxAssemblySize is null ? 500L * 1024 * 1024 : // 500 MB
        throw new ArgumentOutOfRangeException(nameof(maxAssemblySize), "Must be positive");

    /// <summary>
    /// Gets whether strong name validation is required.
    /// Default is false for compatibility.
    /// </summary>
    public bool RequireStrongName { get; init; } = requireStrongName;

    /// <summary>
    /// Gets whether Authenticode signature validation is required.
    /// When enabled, only digitally signed assemblies will be processed.
    /// Default is false for compatibility.
    /// </summary>
    public bool RequireAuthenticodeSignature { get; init; } = requireAuthenticodeSignature;

    /// <summary>
    /// <summary>
    /// Gets whether assembly integrity validation is enabled.
    /// Default is true for security.
    /// </summary>
    public bool EnableIntegrityValidation { get; init; } = enableIntegrityValidation;

    /// <summary>
    /// Gets whether security audit logging is enabled.
    /// Default is true for security monitoring.
    /// </summary>
    public bool EnableAuditLogging { get; init; } = enableAuditLogging;

    /// <summary>
    /// Gets whether to allow loading assemblies with path traversal patterns.
    /// Should always be false for security.
    /// </summary>
    public bool AllowPathTraversal { get; init; } = allowPathTraversal;

    /// <summary>
    /// Gets the default security policy with recommended settings.
    /// </summary>
    public static SecurityPolicy Default => new();

    /// <summary>
    /// Gets a strict security policy with enhanced protections.
    /// </summary>
    public static SecurityPolicy Strict => new(
        maxAnalysisTime: TimeSpan.FromMinutes(2),
        maxMemoryUsage: 512L * 1024 * 1024, // 512 MB
        maxAssemblySize: 500L * 1024 * 1024, // 500 MB
        requireStrongName: true,
        enableIntegrityValidation: true,
        enableAuditLogging: true,
        allowPathTraversal: false);

    /// <summary>
    /// Gets a permissive security policy for development environments.
    /// </summary>
    public static SecurityPolicy Permissive => new(
        maxAnalysisTime: TimeSpan.FromMinutes(10),
        maxMemoryUsage: 4L * 1024 * 1024 * 1024, // 4 GB
        maxAssemblySize: 4L * 1024 * 1024 * 1024, // 4 GB
        requireStrongName: false,
        enableIntegrityValidation: false,
        enableAuditLogging: false,
        allowPathTraversal: false); // Still don't allow this
}
