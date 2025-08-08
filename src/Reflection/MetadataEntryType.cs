namespace Scribe.Reflection;

/// <summary>
/// Defines the types of metadata entries that can be extracted from an assembly.
/// </summary>
public enum MetadataEntryType
{
    /// <summary>
    /// A type definition (class, interface, struct, enum, delegate).
    /// </summary>
    Type = 1,

    /// <summary>
    /// A property definition.
    /// </summary>
    Property = 2,

    /// <summary>
    /// A method definition.
    /// </summary>
    Method = 3,

    /// <summary>
    /// An attribute applied to a type, member, or assembly.
    /// </summary>
    Attribute = 4
}