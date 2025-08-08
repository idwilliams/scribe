using System.Text.RegularExpressions;

namespace Scribe.Kql;

public class KqlParser : IKqlParser
{
    public KqlQuery Parse(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            throw new ArgumentException("Query cannot be empty", nameof(query));

        var parts = query.Split('|', StringSplitOptions.RemoveEmptyEntries)
                         .Select(p => p.Trim())
                         .ToArray();

        if (parts.Length == 0)
            throw new ArgumentException("Invalid query format", nameof(query));

        // First part should be the table name
        var tableName = parts[0];
        var operations = new List<KqlOperation>();

        // Parse remaining parts as operations
        for (int i = 1; i < parts.Length; i++)
        {
            var operation = ParseOperation(parts[i]);
            if (operation != null)
                operations.Add(operation);
        }

        return new KqlQuery
        {
            TableName = tableName,
            Operations = operations
        };
    }

    private KqlOperation? ParseOperation(string operationText)
    {
        operationText = operationText.Trim();

        // Take operation: "take 10"
        if (operationText.StartsWith("take ", StringComparison.OrdinalIgnoreCase))
        {
            var valueText = operationText.Substring(5).Trim();
            if (int.TryParse(valueText, out var takeValue))
            {
                return new KqlOperation
                {
                    Type = "take",
                    Value = takeValue
                };
            }
        }

        // Where operation: "where contains(Name, 'test')"
        if (operationText.StartsWith("where ", StringComparison.OrdinalIgnoreCase))
        {
            var condition = operationText.Substring(6).Trim();
            return new KqlOperation
            {
                Type = "where",
                Condition = ExtractSimpleCondition(condition)
            };
        }

        // Project operation: "project Name, Type"
        if (operationText.StartsWith("project ", StringComparison.OrdinalIgnoreCase))
        {
            var columnsText = operationText.Substring(8).Trim();
            var columns = columnsText.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                    .Select(c => c.Trim())
                                    .ToArray();
            return new KqlOperation
            {
                Type = "project",
                Columns = columns
            };
        }

        return null;
    }

    private string ExtractSimpleCondition(string condition)
    {
        // For simple conditions like "contains(Name, 'test')", extract 'test'
        var match = Regex.Match(condition, @"contains\(.+?,\s*['""](.+?)['""]", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            return match.Groups[1].Value;
        }

        // For simple equality like "Name == 'test'", extract 'test'
        match = Regex.Match(condition, @"\w+\s*==\s*['""](.+?)['""]", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            return match.Groups[1].Value;
        }

        // Return the condition as-is for simple parsing
        return condition;
    }
}
