namespace Scribe.Reflection;

/// <summary>
/// Represents a method with its metadata and attributes.
/// </summary>
public sealed class MethodNode
{
    /// <summary>
    /// Gets the name of the method.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the accessibility of the method (Public, Private, etc.).
    /// </summary>
    public required string Accessibility { get; init; }

    /// <summary>
    /// Gets a value indicating whether the method is static.
    /// </summary>
    public bool IsStatic { get; init; }

    /// <summary>
    /// Gets a value indicating whether the method is a constructor.
    /// </summary>
    public bool IsConstructor { get; init; }

    /// <summary>
    /// Gets a value indicating whether the method is abstract.
    /// </summary>
    public bool IsAbstract { get; init; }

    /// <summary>
    /// Gets a value indicating whether the method is virtual.
    /// </summary>
    public bool IsVirtual { get; init; }

    /// <summary>
    /// Gets the return type of the method.
    /// </summary>
    public string? ReturnType { get; init; }

    /// <summary>
    /// Gets the parameters of the method.
    /// </summary>
    public List<ParameterNode> Parameters { get; init; } = [];

    /// <summary>
    /// Gets the attributes applied to this method.
    /// </summary>
    public List<AttributeNode> Attributes { get; init; } = [];

    /// <summary>
    /// Gets additional metadata properties.
    /// </summary>
    public Dictionary<string, object?> Metadata { get; init; } = [];

    /// <summary>
    /// Determines whether this method has a specific attribute.
    /// </summary>
    /// <param name="attributeTypeName">The full name of the attribute type.</param>
    /// <returns><see langword="true"/> if the method has the attribute; otherwise, <see langword="false"/>.</returns>
    public bool HasAttribute(string attributeTypeName) =>
        Attributes.Exists(a => a.TypeName == attributeTypeName);

    /// <summary>
    /// Returns a string that represents the current method.
    /// </summary>
    /// <returns>A string representation of the method including accessibility and name.</returns>
    public override string ToString() => $"{Accessibility} {(IsStatic ? "static " : "")}{Name}";
}
