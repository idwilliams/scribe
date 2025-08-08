namespace Scribe.Reflection;

/// <summary>
/// Represents a property with its metadata and attributes.
/// </summary>
public sealed class PropertyNode
{
    /// <summary>
    /// Gets the name of the property.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the type of the property.
    /// </summary>
    public required string PropertyType { get; init; }

    /// <summary>
    /// Gets a value indicating whether the property can be read.
    /// </summary>
    public bool CanRead { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether the property can be written.
    /// </summary>
    public bool CanWrite { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether the property is static.
    /// </summary>
    public bool IsStatic { get; init; }

    /// <summary>
    /// Gets the attributes applied to this property.
    /// </summary>
    public List<AttributeNode> Attributes { get; init; } = [];

    /// <summary>
    /// Gets additional metadata properties.
    /// </summary>
    public Dictionary<string, object?> Metadata { get; init; } = [];

    /// <summary>
    /// Determines whether this property has a specific attribute.
    /// </summary>
    /// <param name="attributeTypeName">The full name of the attribute type.</param>
    /// <returns><see langword="true"/> if the property has the attribute; otherwise, <see langword="false"/>.</returns>
    public bool HasAttribute(string attributeTypeName) =>
        Attributes.Exists(a => a.TypeName == attributeTypeName);

    /// <summary>
    /// Gets a specific attribute by type name.
    /// </summary>
    /// <param name="attributeTypeName">The full name of the attribute type.</param>
    /// <returns>The attribute information if found; otherwise, <see langword="null"/>.</returns>
    public AttributeNode? GetAttribute(string attributeTypeName) =>
        Attributes.Find(a => a.TypeName == attributeTypeName);

    /// <summary>
    /// Returns a string that represents the current property.
    /// </summary>
    /// <returns>A string representation of the property in the format "{Name}: {PropertyType}".</returns>
    public override string ToString() => $"{Name}: {PropertyType}";
}
