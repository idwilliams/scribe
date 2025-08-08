
namespace Scribe.Reflection;

/// <summary>
/// High-performance metadata query engine supporting any query pattern.
/// </summary>
public static class MetadataQuery
{
    /// <summary>
    /// Executes a query against metadata entries with optional filtering and projection.
    /// </summary>
    /// <typeparam name="TResult">The type of the query result.</typeparam>
    /// <param name="entries">The metadata entries to query.</param>
    /// <param name="filter">Optional filter predicate to apply.</param>
    /// <param name="projection">Function to project entries to result type.</param>
    /// <returns>Query results.</returns>
    public static IEnumerable<TResult> Query<TResult>(
        IEnumerable<MetadataEntry> entries,
        Func<MetadataEntry, bool>? filter = null,
        Func<MetadataEntry, TResult>? projection = null)
    {
        var query = entries;

        if (filter is not null)
            query = query.Where(filter);

        if (projection is not null)
            return query.Select(projection);

        // If no projection, try to cast directly
        return query.Cast<TResult>();
    }

    /// <summary>
    /// Filters entries by type.
    /// </summary>
    public static IEnumerable<MetadataEntry> OfType(this IEnumerable<MetadataEntry> entries, MetadataEntryType entryType) =>
        entries.Where(e => e.EntryType == entryType);

    /// <summary>
    /// Filters entries by namespace pattern.
    /// </summary>
    public static IEnumerable<MetadataEntry> InNamespace(this IEnumerable<MetadataEntry> entries, string namespacePattern) =>
        entries.Where(e => e.Namespace.Contains(namespacePattern, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Filters entries by type name pattern.
    /// </summary>
    public static IEnumerable<MetadataEntry> WithTypeName(this IEnumerable<MetadataEntry> entries, string typeNamePattern) =>
        entries.Where(e => e.TypeName.Contains(typeNamePattern, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Filters entries by member name pattern.
    /// </summary>
    public static IEnumerable<MetadataEntry> WithMemberName(this IEnumerable<MetadataEntry> entries, string memberNamePattern) =>
        entries.Where(e => e.MemberName is not null && e.MemberName.Contains(memberNamePattern, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Filters entries that have a specific property.
    /// </summary>
    public static IEnumerable<MetadataEntry> WithProperty(this IEnumerable<MetadataEntry> entries, string propertyName) =>
        entries.Where(e => e.HasProperty(propertyName));

    /// <summary>
    /// Filters entries where a property matches a specific value.
    /// </summary>
    public static IEnumerable<MetadataEntry> WithPropertyValue<T>(this IEnumerable<MetadataEntry> entries, string propertyName, T expectedValue) =>
        entries.Where(e => Equals(e.GetProperty<T>(propertyName), expectedValue));

    /// <summary>
    /// Groups entries by a property value.
    /// </summary>
    public static IEnumerable<IGrouping<T, MetadataEntry>> GroupByProperty<T>(this IEnumerable<MetadataEntry> entries, string propertyName) =>
        entries
            .Where(e => e.HasProperty(propertyName))
            .GroupBy(e => e.GetProperty<T>(propertyName)!);

    /// <summary>
    /// Counts entries by a property value.
    /// </summary>
    public static Dictionary<T, int> CountByProperty<T>(this IEnumerable<MetadataEntry> entries, string propertyName) where T : notnull =>
        entries
            .Where(e => e.HasProperty(propertyName))
            .GroupBy(e => e.GetProperty<T>(propertyName)!)
            .ToDictionary(g => g.Key, g => g.Count());

    /// <summary>
    /// Finds all distinct values for a property.
    /// </summary>
    public static IEnumerable<T> DistinctPropertyValues<T>(this IEnumerable<MetadataEntry> entries, string propertyName) =>
        entries
            .Where(e => e.HasProperty(propertyName))
            .Select(e => e.GetProperty<T>(propertyName)!)
            .Where(v => v is not null)
            .Distinct();

    /// <summary>
    /// Converts entries to a lookup by full type name for fast type-based queries.
    /// </summary>
    public static ILookup<string, MetadataEntry> ToTypeLookup(this IEnumerable<MetadataEntry> entries) =>
        entries.ToLookup(e => e.FullTypeName);

    /// <summary>
    /// Converts entries to a lookup by entry type for fast filtering.
    /// </summary>
    public static ILookup<MetadataEntryType, MetadataEntry> ToEntryTypeLookup(this IEnumerable<MetadataEntry> entries) =>
        entries.ToLookup(e => e.EntryType);
}