namespace Scribe.Reflection;

/// <summary>
/// Represents a method or constructor parameter.
/// </summary>
public sealed class ParameterNode
{
    /// <summary>
    /// Gets the name of the parameter.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the type of the parameter.
    /// </summary>
    public required string ParameterType { get; init; }

    /// <summary>
    /// Gets a value indicating whether the parameter has a default value.
    /// </summary>
    public bool HasDefaultValue { get; init; }

    /// <summary>
    /// Gets the default value of the parameter, if any.
    /// </summary>
    public object? DefaultValue { get; init; }

    /// <summary>
    /// Gets a value indicating whether the parameter is optional.
    /// </summary>
    public bool IsOptional { get; init; }

    /// <summary>
    /// Gets the attributes applied to this parameter.
    /// </summary>
    public List<AttributeNode> Attributes { get; init; } = [];

    /// <summary>
    /// Returns a string that represents the current parameter.
    /// </summary>
    /// <returns>A string representation of the parameter in the format "{ParameterType} {Name}".</returns>
    public override string ToString() => $"{ParameterType} {Name}";
}
