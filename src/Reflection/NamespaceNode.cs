namespace Scribe.Reflection;

/// <summary>
/// Represents a namespace with its types.
/// </summary>
public sealed class NamespaceNode
{
    /// <summary>
    /// Gets the name of the namespace.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the types defined in this namespace.
    /// </summary>
    public List<TypeNode> Types { get; init; } = [];

    /// <summary>
    /// Finds a specific type by name within this namespace.
    /// </summary>
    /// <param name="typeName">The name of the type (without namespace).</param>
    /// <returns>The type information if found; otherwise, <see langword="null"/>.</returns>
    public TypeNode? FindType(string typeName) => Types.FirstOrDefault(t => t.Name == typeName);

    /// <summary>
    /// Finds a specific type by full name within this namespace.
    /// </summary>
    /// <param name="fullTypeName">The full type name (namespace.typename).</param>
    /// <returns>The type information if found; otherwise, <see langword="null"/>.</returns>
    public TypeNode? FindTypeByFullName(string fullTypeName) => Types.FirstOrDefault(t => t.FullName == fullTypeName);

    /// <summary>
    /// Returns a string that represents the current namespace.
    /// </summary>
    /// <returns>The name of the namespace.</returns>
    public override string ToString() => Name;
}
