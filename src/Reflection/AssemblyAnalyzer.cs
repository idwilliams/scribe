using System.Reflection;
using Microsoft.Extensions.Logging;

namespace Scribe.Reflection;

/// <summary>
/// High-level analyzer that provides structured access to assembly metadata.
/// Optimized for streaming and lazy evaluation to avoid unnecessary object allocation.
/// </summary>
public sealed class AssemblyAnalyzer : IDisposable
{
    private readonly MetadataAnalyzer _metadataAnalyzer;
    private readonly AccessibilityFilter _accessibilityFilter;
    private readonly string _assemblyFilePath;
    private readonly Lazy<AssemblyNode> _assemblyNode;
    private readonly ILogger? _logger;
    private bool _disposed;

    public AssemblyAnalyzer(string assemblyFilePath) : this(assemblyFilePath, SecurityPolicy.Default) { }

    public AssemblyAnalyzer(string assemblyFilePath, SecurityPolicy securityPolicy) : this(assemblyFilePath, securityPolicy, AccessibilityFilter.PublicOnly) { }

    public AssemblyAnalyzer(string assemblyFilePath, SecurityPolicy securityPolicy, AccessibilityFilter accessibilityFilter) : this(assemblyFilePath, securityPolicy, accessibilityFilter, null) { }

    public AssemblyAnalyzer(string assemblyFilePath, SecurityPolicy securityPolicy, AccessibilityFilter accessibilityFilter, ILogger? logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assemblyFilePath);
        ArgumentNullException.ThrowIfNull(securityPolicy);

        _assemblyFilePath = assemblyFilePath;
        _accessibilityFilter = accessibilityFilter;
        _logger = logger;
        _metadataAnalyzer = new(assemblyFilePath, securityPolicy, logger);

        // Lazy build assembly node only when needed
        _assemblyNode = new(() => BuildAssemblyNode(GetRawMetadata().ToList(), _assemblyFilePath));
    }

    /// <summary>
    /// Gets the complete assembly structure with all types, namespaces, and metadata.
    /// </summary>
    public AssemblyNode Assembly => _assemblyNode.Value;

    /// <summary>
    /// Gets all types defined in the assembly.
    /// </summary>
    public IEnumerable<TypeNode> Types => Assembly.AllTypes;

    /// <summary>
    /// Gets all namespaces defined in the assembly.
    /// </summary>
    public IEnumerable<NamespaceNode> Namespaces => Assembly.Namespaces;

    /// <summary>
    /// Provides direct access to streaming metadata - often more efficient than object model.
    /// </summary>
    public IEnumerable<MetadataEntry> GetRawMetadata() => _metadataAnalyzer.ExtractMetadata(_accessibilityFilter);

    /// <summary>
    /// Provides access to streaming metadata with custom accessibility filtering.
    /// </summary>
    public IEnumerable<MetadataEntry> GetRawMetadata(AccessibilityFilter accessFilter) =>
        _metadataAnalyzer.ExtractMetadata(accessFilter);

    /// <summary>
    /// Finds a specific type by its full name.
    /// </summary>
    public TypeNode? FindType(string fullTypeName) => Assembly.FindType(fullTypeName);

    /// <summary>
    /// Finds all types decorated with the specified attribute.
    /// </summary>
    public IEnumerable<TypeNode> FindTypesWithAttribute(string attributeTypeName) =>
        Types.Where(t => t.Attributes.Any(a => a.TypeName.Contains(attributeTypeName)));

    private static AssemblyNode BuildAssemblyNode(IList<MetadataEntry> metadata, string assemblyFilePath)
    {
        var entryLookup = metadata.ToEntryTypeLookup();
        var typeLookup = metadata.ToTypeLookup();

        var namespaces = entryLookup[MetadataEntryType.Type]
            .Select(typeEntry => new
            {
                TypeNode = BuildTypeNode(typeEntry, typeLookup),
                typeEntry.Namespace
            })
            .GroupBy(x => x.Namespace)
            .Select(g => new NamespaceNode
            {
                Name = g.Key,
                Types = g.Select(x => x.TypeNode).ToList()
            })
            .OrderBy(ns => ns.Name)
            .ToList();

        // Extract actual assembly information
        var assemblyInfo = GetAssemblyInfo(assemblyFilePath);

        return new()
        {
            Name = assemblyInfo.Name,
            FullName = assemblyInfo.FullName,
            Namespaces = namespaces
        };
    }

    private static (string Name, string FullName) GetAssemblyInfo(string assemblyFilePath)
    {
        try
        {
            // Use AssemblyName.GetAssemblyName for safe metadata extraction without loading
            var assemblyName = AssemblyName.GetAssemblyName(assemblyFilePath);
            return (
                Name: assemblyName.Name ?? Path.GetFileNameWithoutExtension(assemblyFilePath),
                FullName: assemblyName.FullName
            );
        }
        catch
        {
            // Fallback to file name if assembly name extraction fails
            var fileName = Path.GetFileNameWithoutExtension(assemblyFilePath);
            return (
                Name: fileName,
                FullName: $"{fileName}, Version=0.0.0.0"
            );
        }
    }

    private static TypeNode BuildTypeNode(MetadataEntry typeEntry, ILookup<string, MetadataEntry> typeLookup)
    {
        var typeEntries = typeLookup[typeEntry.FullTypeName].ToList();

        List<PropertyNode> properties = [];
        List<MethodNode> methods = [];
        List<AttributeNode> attributes = [];

        foreach (var entry in typeEntries)
        {
            switch (entry.EntryType)
            {
                case MetadataEntryType.Property:
                    properties.Add(BuildPropertyNode(entry, typeEntries));
                    break;
                case MetadataEntryType.Method:
                    methods.Add(BuildMethodNode(entry, typeEntries));
                    break;
                case MetadataEntryType.Attribute when
                    entry.GetProperty<string>(nameof(AttributeNode.TargetKind)) == nameof(TypeNode):
                    attributes.Add(BuildAttributeNode(entry));
                    break;
            }
        }

        return new()
        {
            Name = typeEntry.TypeName,
            Namespace = typeEntry.Namespace,
            TypeKind = typeEntry.GetProperty<string>(nameof(TypeNode.TypeKind)) ?? "Unknown",
            IsPublic = typeEntry.GetProperty<bool>(nameof(TypeNode.IsPublic)),
            IsAbstract = typeEntry.GetProperty<bool>(nameof(TypeNode.IsAbstract)),
            IsSealed = typeEntry.GetProperty<bool>(nameof(TypeNode.IsSealed)),
            Properties = properties,
            Methods = methods,
            Attributes = attributes
        };
    }

    private static PropertyNode BuildPropertyNode(MetadataEntry propertyEntry, IList<MetadataEntry> typeEntries)
    {
        var attributes = typeEntries
            .Where(e => e.EntryType == MetadataEntryType.Attribute &&
                      e.GetProperty<string>(nameof(AttributeNode.TargetKind)) == nameof(PropertyNode) &&
                      e.GetProperty<string>(nameof(AttributeNode.TargetMemberName)) == propertyEntry.MemberName)
            .Select(BuildAttributeNode)
            .ToList();

        return new()
        {
            Name = propertyEntry.MemberName ?? "Unknown",
            PropertyType = propertyEntry.GetProperty<string>(nameof(PropertyNode.PropertyType)) ?? "Unknown",
            Attributes = attributes
        };
    }

    private static MethodNode BuildMethodNode(MetadataEntry methodEntry, IList<MetadataEntry> typeEntries)
    {
        var attributes = typeEntries
            .Where(e => e.EntryType == MetadataEntryType.Attribute &&
                      e.GetProperty<string>(nameof(AttributeNode.TargetKind)) == nameof(MethodNode) &&
                      e.GetProperty<string>(nameof(AttributeNode.TargetMemberName)) == methodEntry.MemberName)
            .Select(BuildAttributeNode)
            .ToList();

        return new()
        {
            Name = methodEntry.MemberName ?? "Unknown",
            Accessibility = methodEntry.GetProperty<string>(nameof(MethodNode.Accessibility)) ?? "Unknown",
            IsStatic = methodEntry.GetProperty<bool>(nameof(MethodNode.IsStatic)),
            IsConstructor = methodEntry.GetProperty<bool>(nameof(MethodNode.IsConstructor)),
            Parameters = [],
            Attributes = attributes
        };
    }

    private static AttributeNode BuildAttributeNode(MetadataEntry attributeEntry)
    {
        var constructorArgs = new List<AttributeValue>();
        var namedArgs = new List<AttributeValue>();

        foreach (var kvp in attributeEntry.Properties.Where(p => p.Key.StartsWith("Arg")))
            constructorArgs.Add(new() { Value = kvp.Value });

        foreach (var kvp in attributeEntry.Properties.Where(p => !p.Key.StartsWith("Arg") &&
                                                                   p.Key != nameof(AttributeNode.TypeName) &&
                                                                   p.Key != nameof(AttributeNode.TargetKind) &&
                                                                   p.Key != nameof(AttributeNode.TargetMemberName)))
            namedArgs.Add(new() { Name = kvp.Key, Value = kvp.Value });

        return new()
        {
            TypeName = attributeEntry.GetProperty<string>(nameof(AttributeNode.TypeName)) ?? "Unknown",
            TargetKind = attributeEntry.GetProperty<string>(nameof(AttributeNode.TargetKind)) ?? "Unknown",
            TargetMemberName = attributeEntry.GetProperty<string>(nameof(AttributeNode.TargetMemberName)),
            ConstructorArguments = constructorArgs,
            NamedArguments = namedArgs
        };
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _metadataAnalyzer?.Dispose();
            _disposed = true;
        }
    }
}