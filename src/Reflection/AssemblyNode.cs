namespace Scribe.Reflection;

/// <summary>
/// Represents an assembly with its namespaces and metadata.
/// </summary>
public sealed class AssemblyNode
{
    /// <summary>
    /// Gets the name of the assembly.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the full name of the assembly.
    /// </summary>
    public required string FullName { get; init; }

    /// <summary>
    /// Gets the location of the assembly file.
    /// </summary>
    public string? Location { get; init; }

    /// <summary>
    /// Gets the namespaces defined in this assembly.
    /// </summary>
    public List<NamespaceNode> Namespaces { get; init; } = [];

    /// <summary>
    /// Gets the assembly-level attributes.
    /// </summary>
    public List<AttributeNode> Attributes { get; init; } = [];

    /// <summary>
    /// Gets additional assembly metadata.
    /// </summary>
    public Dictionary<string, object?> Metadata { get; init; } = [];

    /// <summary>
    /// Gets all types from all namespaces.
    /// </summary>
    public IEnumerable<TypeNode> AllTypes =>
        Namespaces.SelectMany(ns => ns.Types);

    /// <summary>
    /// Finds a specific type by full name.
    /// </summary>
    /// <param name="fullTypeName">The full type name (namespace.typename).</param>
    /// <returns>The type information if found; otherwise, <see langword="null"/>.</returns>
    public TypeNode? FindType(string fullTypeName) =>
        AllTypes.FirstOrDefault(t => $"{t.Namespace}.{t.Name}" == fullTypeName);

    /// <summary>
    /// Finds a namespace by name.
    /// </summary>
    /// <param name="namespaceName">The name of the namespace.</param>
    /// <returns>The namespace information if found; otherwise, <see langword="null"/>.</returns>
    public NamespaceNode? FindNamespace(string namespaceName) =>
        Namespaces.Find(ns => ns.Name == namespaceName);

    /// <summary>
    /// Returns a string that represents the current assembly.
    /// </summary>
    /// <returns>The name of the assembly.</returns>
    public override string ToString() => Name;
}
