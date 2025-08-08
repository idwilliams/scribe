namespace Scribe.Reflection;

/// <summary>
/// Represents a single unit of metadata extracted from an assembly.
/// </summary>
public sealed record MetadataEntry
{
    /// <summary>
    /// Gets the type of metadata this entry represents.
    /// </summary>
    public required MetadataEntryType EntryType { get; init; }

    /// <summary>
    /// Gets the fully qualified namespace of the containing type.
    /// </summary>
    public required string Namespace { get; init; }

    /// <summary>
    /// Gets the name of the type containing this metadata.
    /// </summary>
    public required string TypeName { get; init; }

    /// <summary>
    /// Gets the name of the member (property, method, attribute type, etc.).
    /// </summary>
    /// <remarks>
    /// For attributes, this is the short attribute name (without "Attribute" suffix).
    /// </remarks>
    public string? MemberName { get; init; }

    /// <summary>
    /// Gets additional properties specific to this metadata entry.
    /// </summary>
    /// <remarks>
    /// Keys are property names, values are the property values.
    /// This extensible design supports any query pattern.
    /// </remarks>
    public Dictionary<string, object?> Properties { get; init; } = [];

    /// <summary>
    /// Gets the full type name (namespace + type name).
    /// </summary>
    public string FullTypeName => string.IsNullOrEmpty(Namespace) ? TypeName : $"{Namespace}.{TypeName}";

    /// <summary>
    /// Gets a property value by name with type conversion.
    /// </summary>
    /// <typeparam name="T">The expected type of the property value.</typeparam>
    /// <param name="propertyName">The name of the property to retrieve.</param>
    /// <returns>The property value if found and convertible; otherwise, the default value of <typeparamref name="T"/>.</returns>
    public T? GetProperty<T>(string propertyName)
    {
        if (Properties.TryGetValue(propertyName, out var value) && value is T typedValue)
        {
            return typedValue;
        }
        return default;
    }

    // Factory methods for creating specific types of metadata entries

    /// <summary>
    /// Creates a metadata entry for a type definition.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <param name="namespaceName">The namespace containing the type.</param>
    /// <param name="properties">Additional properties for the type.</param>
    /// <returns>A new metadata entry representing a type.</returns>
    public static MetadataEntry CreateTypeEntry(string typeName, string namespaceName, Dictionary<string, object?> properties) =>
        new()
        {
            EntryType = MetadataEntryType.Type,
            TypeName = typeName,
            Namespace = namespaceName,
            Properties = properties
        };

    /// <summary>
    /// Creates a metadata entry for a property definition.
    /// </summary>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="typeName">The name of the containing type.</param>
    /// <param name="namespaceName">The namespace containing the type.</param>
    /// <param name="properties">Additional properties for the property.</param>
    /// <returns>A new metadata entry representing a property.</returns>
    public static MetadataEntry CreatePropertyEntry(string propertyName, string typeName, string namespaceName, Dictionary<string, object?> properties) =>
        new()
        {
            EntryType = MetadataEntryType.Property,
            MemberName = propertyName,
            TypeName = typeName,
            Namespace = namespaceName,
            Properties = properties
        };

    /// <summary>
    /// Creates a metadata entry for a method definition.
    /// </summary>
    /// <param name="methodName">The name of the method.</param>
    /// <param name="typeName">The name of the containing type.</param>
    /// <param name="namespaceName">The namespace containing the type.</param>
    /// <param name="properties">Additional properties for the method.</param>
    /// <returns>A new metadata entry representing a method.</returns>
    public static MetadataEntry CreateMethodEntry(string methodName, string typeName, string namespaceName, Dictionary<string, object?> properties) =>
        new()
        {
            EntryType = MetadataEntryType.Method,
            MemberName = methodName,
            TypeName = typeName,
            Namespace = namespaceName,
            Properties = properties
        };

    /// <summary>
    /// Creates a metadata entry for an attribute definition.
    /// </summary>
    /// <param name="attributeName">The short name of the attribute (without "Attribute" suffix).</param>
    /// <param name="typeName">The name of the target type.</param>
    /// <param name="namespaceName">The namespace containing the target type.</param>
    /// <param name="properties">Additional properties for the attribute.</param>
    /// <returns>A new metadata entry representing an attribute.</returns>
    public static MetadataEntry CreateAttributeEntry(string attributeName, string typeName, string namespaceName, Dictionary<string, object?> properties) =>
        new()
        {
            EntryType = MetadataEntryType.Attribute,
            MemberName = attributeName,
            TypeName = typeName,
            Namespace = namespaceName,
            Properties = properties
        };

    /// <summary>
    /// Determines whether this entry has a property with the specified name.
    /// </summary>
    /// <param name="propertyName">The name of the property to check.</param>
    /// <returns><see langword="true"/> if the property exists; otherwise, <see langword="false"/>.</returns>
    public bool HasProperty(string propertyName) => Properties.ContainsKey(propertyName);
}