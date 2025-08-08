using Scribe.Reflection;

namespace Scribe.Kql;

public class KqlEngine(MetadataAnalyzer analyzer) : IKqlEngine
{
    private readonly KqlParser _parser = new();
    private readonly IDataProvider _dataProvider = new DataProvider(analyzer ?? throw new ArgumentNullException(nameof(analyzer)));

    public KqlResult Execute(string query)
    {
        var parsedQuery = _parser.Parse(query);
        return ExecuteQuery(parsedQuery);
    }

    private KqlResult ExecuteQuery(KqlQuery query)
    {
        // Get data from the table
        IEnumerable<KqlRow> data = _dataProvider.GetData(query.TableName);

        // Apply operations in sequence (keep as IEnumerable to avoid intermediate materialization)
        foreach (var operation in query.Operations)
        {
            data = ApplyOperation(data, operation);
        }

        // Materialize once for both schema inference and result
        var materializedData = data.ToList();

        // Get or infer schema
        var schema = _dataProvider.GetSchema(query.TableName);
        var columns = schema?.Columns ?? InferSchema(materializedData);

        return new KqlResult
        {
            Rows = materializedData,
            Columns = [.. columns]
        };
    }

    private static IEnumerable<KqlRow> ApplyOperation(IEnumerable<KqlRow> data, KqlOperation operation)
    {
        return operation.Type switch
        {
            "take" => data.Take(operation.Value),
            "where" => data.Where(row => EvaluateWhereCondition(row, operation.Condition!)),
            "project" => data.Select(row => ProjectRow(row, operation.Columns!)),
            _ => data
        };
    }

    private static bool EvaluateWhereCondition(KqlRow row, string condition)
    {
        // Simple contains-based filtering for now
        return row.Values.Values.Any(v => v?.ToString()?.Contains(condition, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static KqlRow ProjectRow(KqlRow row, string[] columns)
    {
        var projectedValues = new Dictionary<string, object?>();
        foreach (var column in columns)
        {
            if (row.Values.TryGetValue(column, out var value))
            {
                projectedValues[column] = value;
            }
        }
        return new KqlRow { Values = projectedValues };
    }

    private static IEnumerable<KqlColumnSchema> InferSchema(IEnumerable<KqlRow> data)
    {
        var firstRow = data.FirstOrDefault();
        if (firstRow == null) return [];

        return firstRow.Values.Select(kvp => new KqlColumnSchema(kvp.Key, kvp.Value?.GetType() ?? typeof(object)));
    }
}