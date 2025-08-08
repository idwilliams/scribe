namespace Scribe.Reflection;

/// <summary>
/// Represents an attribute with its values and metadata.
/// </summary>
public sealed class AttributeNode
{
    /// <summary>
    /// Gets the full type name of the attribute.
    /// </summary>
    public required string TypeName { get; init; }

    /// <summary>
    /// Gets the short name of the attribute (without "Attribute" suffix).
    /// </summary>
    public string Name => GetShortAttributeName(TypeName);

    /// <summary>
    /// Gets the kind of target this attribute is applied to (Type, Property, Method, etc.).
    /// </summary>
    public required string TargetKind { get; init; }

    /// <summary>
    /// Gets the name of the target member, if applicable.
    /// </summary>
    public string? TargetMemberName { get; init; }

    /// <summary>
    /// Gets the constructor arguments passed to the attribute.
    /// </summary>
    public List<AttributeValue> ConstructorArguments { get; init; } = [];

    /// <summary>
    /// Gets the named properties/fields set on the attribute.
    /// </summary>
    public List<AttributeValue> NamedArguments { get; init; } = [];

    /// <summary>
    /// Gets all attribute values (constructor + named arguments) as a dictionary.
    /// </summary>
    /// <remarks>
    /// This property is lazily computed and cached for performance.
    /// </remarks>
    public Dictionary<string, object?> Values => _values ??= ComputeValues();

    private Dictionary<string, object?>? _values;

    /// <summary>
    /// Computes the values dictionary from constructor and named arguments.
    /// </summary>
    /// <returns>A dictionary containing all attribute values.</returns>
    private Dictionary<string, object?> ComputeValues()
    {
        var capacity = ConstructorArguments.Count + NamedArguments.Count;
        var values = new Dictionary<string, object?>(capacity);

        // Add constructor arguments with indexed names
        for (int i = 0; i < ConstructorArguments.Count; i++)
        {
            values[$"Arg{i}"] = ConstructorArguments[i].Value;
        }

        // Add named arguments
        foreach (var namedArg in NamedArguments)
        {
            if (!string.IsNullOrEmpty(namedArg.Name))
            {
                values[namedArg.Name] = namedArg.Value;
            }
        }

        return values;
    }

    /// <summary>
    /// Gets a specific attribute value by name.
    /// </summary>
    /// <typeparam name="T">The expected type of the value.</typeparam>
    /// <param name="valueName">The name of the value to get.</param>
    /// <returns>The value if found and convertible; otherwise, the default value of <typeparamref name="T"/>.</returns>
    public T? GetValue<T>(string valueName)
    {
        if (Values.TryGetValue(valueName, out var value) && value is T typedValue)
            return typedValue;

        return default;
    }

    /// <summary>
    /// Gets the short form of an attribute name by removing the namespace and "Attribute" suffix.
    /// </summary>
    /// <param name="fullName">The full attribute type name.</param>
    /// <returns>The short attribute name.</returns>
    /// <example>
    /// "System.ComponentModel.DataAnnotations.RequiredAttribute" becomes "Required"
    /// "MyNamespace.CustomAttribute" becomes "Custom"
    /// "SomeClass" (no Attribute suffix) becomes "SomeClass"
    /// </example>
    internal static string GetShortAttributeName(string fullName)
    {
        if (string.IsNullOrEmpty(fullName))
            return fullName;

        var lastDot = fullName.LastIndexOf('.');
        var shortName = lastDot > 0 ? fullName.Substring(lastDot + 1) : fullName;
        return shortName.EndsWith("Attribute") ? shortName[..^9] : shortName;
    }

    /// <summary>
    /// Returns a string that represents the current attribute.
    /// </summary>
    /// <returns>The short name of the attribute.</returns>
    public override string ToString() => Name;
}
