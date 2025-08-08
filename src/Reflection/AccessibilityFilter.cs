namespace Scribe.Reflection;

/// <summary>
/// Defines the accessibility levels to include when extracting metadata.
/// </summary>
public enum AccessibilityFilter
{
    /// <summary>
    /// Include only public members and types.
    /// Safe for analyzing untrusted assemblies.
    /// </summary>
    PublicOnly,

    /// <summary>
    /// Include public and internal members and types.
    /// Useful for analyzing assembly structure and internal APIs.
    /// </summary>
    PublicAndInternal,

    /// <summary>
    /// Include all members and types regardless of accessibility.
    /// Essential for comprehensive assembly analysis.
    /// Provides complete visibility into assembly structure.
    /// </summary>
    All
}
