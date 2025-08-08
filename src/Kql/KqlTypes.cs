namespace Scribe.Kql;

public record KqlResult
{
    public required List<KqlRow> Rows { get; init; }
    public required List<KqlColumnSchema> Columns { get; init; }
}

public record KqlRow
{
    public required Dictionary<string, object?> Values { get; init; }
}

public record KqlQuery
{
    public required string TableName { get; init; }
    public required List<KqlOperation> Operations { get; init; }
}

public record KqlOperation
{
    public required string Type { get; init; }
    public int Value { get; init; }
    public string? Condition { get; init; }
    public string[]? Columns { get; init; }
}
