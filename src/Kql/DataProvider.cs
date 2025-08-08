using Scribe.Reflection;

namespace Scribe.Kql;

/// <summary>
/// Data provider that exposes MetadataEntry objects as-is, without any predetermined structure.
/// </summary>
public class DataProvider : IDataProvider
{
    private readonly MetadataAnalyzer _analyzer;
    private readonly Lazy<List<MetadataEntry>> _metadata;
    private readonly Lazy<Dictionary<string, TableInfo>> _tables;

    public DataProvider(MetadataAnalyzer analyzer)
    {
        _analyzer = analyzer ?? throw new ArgumentNullException(nameof(analyzer));
        _metadata = new Lazy<List<MetadataEntry>>(() => _analyzer.ExtractMetadata().ToList());
        _tables = new Lazy<Dictionary<string, TableInfo>>(() => BuildTables(_metadata.Value));
    }

    private record TableInfo(string Name, List<MetadataEntry> Entries, HashSet<string> AllPropertyKeys);

    private Dictionary<string, TableInfo> BuildTables(List<MetadataEntry> allEntries)
    {
        var tables = new Dictionary<string, TableInfo>();

        // Group by EntryType -> Tables
        foreach (var entryGroup in allEntries.GroupBy(e => e.EntryType))
        {
            var singularName = entryGroup.Key.ToString();
            var pluralName = Pluralize(singularName); // User-friendly plural table names
            var entries = entryGroup; // Keep as IEnumerable until we need to transform

            // Transform entries based on type for user-friendly schema
            var transformedEntries = entryGroup.Key == MetadataEntryType.Attribute
                ? TransformAttributeEntries([.. entries]) // Only materialize when transformation is needed
                : [.. entries];

            // All unique property keys -> Columns (from transformed entries)
            var allPropertyKeys = new HashSet<string>();
            foreach (var entry in transformedEntries)
            {
                foreach (var key in entry.Properties.Keys)
                {
                    allPropertyKeys.Add(key);
                }
            }

            tables[pluralName] = new TableInfo(pluralName, transformedEntries, allPropertyKeys);
        }

        return tables;
    }

    /// <summary>
    /// Transforms attribute entries to be more user-friendly by consolidating
    /// dynamic properties into a Properties dictionary while preserving the dynamic nature.
    /// </summary>
    private static List<MetadataEntry> TransformAttributeEntries(List<MetadataEntry> attributeEntries)
    {
        return [.. attributeEntries.Select(entry =>
        {
            var transformedProperties = new Dictionary<string, object?>();
            var attributeProperties = new Dictionary<string, object?>();

            // Separate core metadata from attribute-specific properties
            foreach (var (key, value) in entry.Properties)
            {
                if (IsCoreAttributeProperty(key))
                {
                    transformedProperties[key] = value;
                }
                else
                {
                    attributeProperties[key] = value;
                }
            }

            // Add Properties dictionary if we have attribute-specific properties
            if (attributeProperties.Count > 0)
            {
                transformedProperties["Properties"] = attributeProperties;
            }

            return entry with { Properties = transformedProperties };
        })];
    }

    /// <summary>
    /// Determines if a property key represents core attribute metadata vs attribute-specific properties.
    /// This stays dynamic by checking for known core properties rather than hard-coding attribute properties.
    /// </summary>
    private static bool IsCoreAttributeProperty(string key)
    {
        return key is "TypeName" or "TargetKind" or "TargetMemberName";
    }

    public IEnumerable<KqlRow> GetData(string tableName)
    {
        if (!_tables.Value.TryGetValue(tableName, out var tableInfo))
        {
            return [];
        }

        return tableInfo.Entries.Select(entry => new KqlRow
        {
            Values = entry.Properties
        });
    }

    public KqlTableSchema? GetSchema(string tableName)
    {
        if (!_tables.Value.TryGetValue(tableName, out var tableInfo))
        {
            return null;
        }

        var columns = tableInfo.AllPropertyKeys
            .OrderBy(key => key)
            .Select(key => new KqlColumnSchema(key, typeof(object)))
            .ToList();

        return new KqlTableSchema(tableInfo.Name, columns);
    }

    /// <summary>
    /// Returns the plural form of a singular English noun using standard rules.
    /// </summary>
    private static string Pluralize(string singular)
    {
        if (string.IsNullOrEmpty(singular))
            return singular;

        // Words ending in 'y' after consonant: city -> cities
        if (singular.Length > 1 && singular.EndsWith('y') && IsConsonant(singular[^2]))
            return singular[..^1] + "ies";

        // Words ending in 's', 'sh', 'ch', 'x', 'z': box -> boxes
        if (EndsWithAny(singular, "s", "sh", "ch", "x", "z"))
            return singular + "es";

        // Words ending in 'f' or 'fe': leaf -> leaves, knife -> knives
        if (singular.EndsWith("fe", StringComparison.OrdinalIgnoreCase))
            return singular[..^2] + "ves";
        if (singular.EndsWith("f", StringComparison.OrdinalIgnoreCase))
            return singular[..^1] + "ves";

        // Words ending in 'o' after consonant: hero -> heroes
        if (singular.Length > 1 && singular.EndsWith('o') && IsConsonant(singular[^2]))
            return singular + "es";

        // Default: just add 's'
        return singular + "s";
    }

    /// <summary>
    /// Determines if a character is a consonant (not a vowel).
    /// </summary>
    private static bool IsConsonant(char c) =>
        !"aeiouAEIOU".Contains(c);

    /// <summary>
    /// Returns true if the word ends with any of the provided endings.
    /// </summary>
    private static bool EndsWithAny(string word, params string[] endings)
    {
        foreach (var ending in endings)
            if (word.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }
}