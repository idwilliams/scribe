namespace Scribe.Reflection;

/// <summary>
/// Represents a value (argument or property) on an attribute.
/// </summary>
public sealed class AttributeValue
{
    /// <summary>
    /// Gets the name of the value (for named arguments).
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Gets the value itself.
    /// </summary>
    public object? Value { get; init; }

    /// <summary>
    /// Gets the type of the value.
    /// </summary>
    public string? ValueType { get; init; }

    /// <summary>
    /// Returns a string that represents the current attribute value.
    /// </summary>
    /// <returns>A string representation of the value, optionally prefixed with the name for named arguments.</returns>
    public override string ToString() =>
        Name is null or "" ? $"{Value}" : $"{Name} = {Value}";
}
