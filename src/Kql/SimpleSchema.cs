namespace Scribe.Kql;

public record KqlColumnSchema(string Name, Type DataType);

public record KqlTableSchema(string Name, IReadOnlyList<KqlColumnSchema> Columns);

public interface IDataProvider
{
    IEnumerable<KqlRow> GetData(string tableName);
    KqlTableSchema? GetSchema(string tableName);
}

public interface IKqlParser
{
    KqlQuery Parse(string query);
}

public interface IKqlEngine
{
    KqlResult Execute(string query);
}
