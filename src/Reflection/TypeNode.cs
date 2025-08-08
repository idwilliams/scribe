namespace Scribe.Reflection;

/// <summary>
/// Represents a type with its metadata and members.
/// </summary>
/// <remarks>
/// This is a public data structure that can be constructed, serialized, and tested independently.
/// </remarks>
public sealed class TypeNode
{
    /// <summary>
    /// Gets the name of the type (without namespace).
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the namespace containing this type.
    /// </summary>
    public required string Namespace { get; init; }

    /// <summary>
    /// Gets the full name of the type (namespace.typename).
    /// </summary>
    public string FullName => string.IsNullOrEmpty(Namespace) ? Name : $"{Namespace}.{Name}";

    /// <summary>
    /// Gets the kind of type (Class, Interface, Struct, Enum, Delegate).
    /// </summary>
    public required string TypeKind { get; init; }

    /// <summary>
    /// Gets a value indicating whether the type is public.
    /// </summary>
    public bool IsPublic { get; init; }

    /// <summary>
    /// Gets a value indicating whether the type is abstract.
    /// </summary>
    public bool IsAbstract { get; init; }

    /// <summary>
    /// Gets a value indicating whether the type is sealed.
    /// </summary>
    public bool IsSealed { get; init; }

    /// <summary>
    /// Gets the properties defined on this type.
    /// </summary>
    public List<PropertyNode> Properties { get; init; } = [];

    /// <summary>
    /// Gets the methods defined on this type.
    /// </summary>
    public List<MethodNode> Methods { get; init; } = [];

    /// <summary>
    /// Gets the attributes applied to this type.
    /// </summary>
    public List<AttributeNode> Attributes { get; init; } = [];

    /// <summary>
    /// Gets additional metadata properties.
    /// </summary>
    public Dictionary<string, object?> Metadata { get; init; } = [];

    /// <summary>
    /// Finds a specific property by name.
    /// </summary>
    /// <param name="propertyName">The name of the property to find.</param>
    /// <returns>The property information if found; otherwise, <see langword="null"/>.</returns>
    public PropertyNode? FindProperty(string propertyName) =>
        Properties.Find(p => p.Name == propertyName);

    /// <summary>
    /// Finds a specific method by name.
    /// </summary>
    /// <param name="methodName">The name of the method to find.</param>
    /// <returns>The method information if found; otherwise, <see langword="null"/>.</returns>
    public MethodNode? FindMethod(string methodName) =>
        Methods.Find(m => m.Name == methodName);

    /// <summary>
    /// Determines whether this type has a specific attribute.
    /// </summary>
    /// <param name="attributeTypeName">The full name of the attribute type.</param>
    /// <returns><see langword="true"/> if the type has the attribute; otherwise, <see langword="false"/>.</returns>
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
    /// Returns a string that represents the current type.
    /// </summary>
    /// <returns>A string representation of the type in the format "{TypeKind}: {FullName}".</returns>
    public override string ToString() => $"{TypeKind}: {FullName}";
}
