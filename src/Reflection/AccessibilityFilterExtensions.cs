namespace Scribe.Reflection;

/// <summary>
/// Extension methods for working with accessibility filtering.
/// ENHANCED: Support fine-grained filtering for comprehensive analysis scenarios.
/// </summary>
public static class AccessibilityFilterExtensions
{
    /// <summary>
    /// Determines whether a type should be included based on its accessibility level.
    /// OPTIMIZED: Supports comprehensive type discovery for detailed analysis.
    /// </summary>
    /// <param name="filter">The accessibility filter to apply.</param>
    /// <param name="isPublic">Whether the type is public.</param>
    /// <param name="isInternal">Whether the type is internal.</param>
    /// <param name="isProtected">Whether the type is protected.</param>
    /// <returns>True if the type should be included.</returns>
    public static bool ShouldIncludeType(this AccessibilityFilter filter, bool isPublic, bool isInternal = false, bool isProtected = false) =>
        filter switch
        {
            AccessibilityFilter.PublicOnly => isPublic,
            AccessibilityFilter.PublicAndInternal => isPublic || isInternal,
            AccessibilityFilter.All => true, // Include everything for comprehensive analysis
            _ => false
        };

    /// <summary>
    /// Determines whether a member should be included based on its accessibility.
    /// OPTIMIZED: Enables analysis of internal implementation details when needed.
    /// </summary>
    /// <param name="filter">The accessibility filter to apply.</param>
    /// <param name="isPublic">Whether the member is public.</param>
    /// <param name="isInternal">Whether the member is internal.</param>
    /// <param name="isProtected">Whether the member is protected.</param>
    /// <param name="isPrivate">Whether the member is private.</param>
    /// <returns>True if the member should be included.</returns>
    public static bool ShouldIncludeMember(this AccessibilityFilter filter, bool isPublic, bool isInternal = false, bool isProtected = false, bool isPrivate = false) =>
        filter switch
        {
            AccessibilityFilter.PublicOnly => isPublic,
            AccessibilityFilter.PublicAndInternal => isPublic || isInternal,
            AccessibilityFilter.All => true, // Include all members for comprehensive analysis
            _ => false
        };
}
