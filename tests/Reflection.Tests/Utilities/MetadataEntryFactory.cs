namespace Reflection.Tests.Utilities;

/// <summary>
/// Provides factory methods for creating test metadata entries.
/// </summary>
public static class MetadataEntryFactory
{
    /// <summary>
    /// Creates a test type metadata entry.
    /// </summary>
    public static MetadataEntry CreateTypeEntry(
        string typeName = "TestType",
        string nameSpace = "Test.Namespace",
        bool isPublic = true,
        bool isAbstract = false,
        bool isSealed = false,
        string typeKind = "Class")
    {
        return new MetadataEntry
        {
            EntryType = MetadataEntryType.Type,
            TypeName = typeName,
            Namespace = nameSpace,
            Properties = new Dictionary<string, object?>
            {
                [nameof(TypeNode.IsPublic)] = isPublic,
                [nameof(TypeNode.IsAbstract)] = isAbstract,
                [nameof(TypeNode.IsSealed)] = isSealed,
                [nameof(TypeNode.TypeKind)] = typeKind
            }
        };
    }

    /// <summary>
    /// Creates a test property metadata entry.
    /// </summary>
    public static MetadataEntry CreatePropertyEntry(
        string propertyName = "TestProperty",
        string typeName = "TestType",
        string nameSpace = "Test.Namespace",
        string propertyType = "System.String")
    {
        return new MetadataEntry
        {
            EntryType = MetadataEntryType.Property,
            TypeName = typeName,
            Namespace = nameSpace,
            MemberName = propertyName,
            Properties = new Dictionary<string, object?>
            {
                [nameof(PropertyNode.PropertyType)] = propertyType
            }
        };
    }

    /// <summary>
    /// Creates a test method metadata entry.
    /// </summary>
    public static MetadataEntry CreateMethodEntry(
        string methodName = "TestMethod",
        string typeName = "TestType",
        string nameSpace = "Test.Namespace",
        string accessibility = "Public",
        bool isStatic = false,
        bool isConstructor = false)
    {
        return new MetadataEntry
        {
            EntryType = MetadataEntryType.Method,
            TypeName = typeName,
            Namespace = nameSpace,
            MemberName = methodName,
            Properties = new Dictionary<string, object?>
            {
                [nameof(MethodNode.Accessibility)] = accessibility,
                [nameof(MethodNode.IsStatic)] = isStatic,
                [nameof(MethodNode.IsConstructor)] = isConstructor
            }
        };
    }

    /// <summary>
    /// Creates a test attribute metadata entry.
    /// </summary>
    public static MetadataEntry CreateAttributeEntry(
        string attributeTypeName = "TestAttribute",
        string targetTypeName = "TestType",
        string nameSpace = "Test.Namespace",
        string targetKind = "Type",
        string? targetMemberName = null,
        Dictionary<string, object?>? additionalProperties = null)
    {
        var properties = new Dictionary<string, object?>
        {
            [nameof(AttributeNode.TypeName)] = attributeTypeName,
            [nameof(AttributeNode.TargetKind)] = targetKind,
            [nameof(AttributeNode.TargetMemberName)] = targetMemberName
        };

        if (additionalProperties is not null)
        {
            foreach (var kvp in additionalProperties)
            {
                properties[kvp.Key] = kvp.Value;
            }
        }

        return new MetadataEntry
        {
            EntryType = MetadataEntryType.Attribute,
            TypeName = targetTypeName,
            Namespace = nameSpace,
            MemberName = GetShortAttributeName(attributeTypeName),
            Properties = properties
        };
    }

    /// <summary>
    /// Creates a test attribute metadata entry with explicit constructor and named arguments.
    /// </summary>
    public static MetadataEntry CreateAttributeEntryWithArguments(
        string attributeTypeName = "TestAttribute",
        string targetTypeName = "TestType",
        string nameSpace = "Test.Namespace",
        string targetKind = "Type",
        string? targetMemberName = null,
        object[]? constructorArguments = null,
        Dictionary<string, object?>? namedArguments = null)
    {
        var properties = new Dictionary<string, object?>
        {
            [nameof(AttributeNode.TypeName)] = attributeTypeName,
            [nameof(AttributeNode.TargetKind)] = targetKind,
            [nameof(AttributeNode.TargetMemberName)] = targetMemberName
        };

        // Add constructor arguments as Arg0, Arg1, etc.
        if (constructorArguments is not null)
        {
            for (int i = 0; i < constructorArguments.Length; i++)
            {
                properties[$"Arg{i}"] = constructorArguments[i];
            }
        }

        // Add named arguments
        if (namedArguments is not null)
        {
            foreach (var kvp in namedArguments)
            {
                properties[kvp.Key] = kvp.Value;
            }
        }

        return new MetadataEntry
        {
            EntryType = MetadataEntryType.Attribute,
            TypeName = targetTypeName,
            Namespace = nameSpace,
            MemberName = GetShortAttributeName(attributeTypeName),
            Properties = properties
        };
    }

    /// <summary>
    /// Creates a collection of related metadata entries for a complete type.
    /// </summary>
    public static IList<MetadataEntry> CreateCompleteTypeMetadata(
        string typeName = "TestType",
        string nameSpace = "Test.Namespace",
        string[]? propertyNames = null,
        string[]? methodNames = null)
    {
        var entries = new List<MetadataEntry>();

        // Add type entry
        entries.Add(CreateTypeEntry(typeName, nameSpace));

        // Add property entries
        propertyNames ??= ["Property1", "Property2"];
        foreach (var propName in propertyNames)
        {
            entries.Add(CreatePropertyEntry(propName, typeName, nameSpace));
        }

        // Add method entries
        methodNames ??= ["Method1", "Method2"];
        foreach (var methodName in methodNames)
        {
            entries.Add(CreateMethodEntry(methodName, typeName, nameSpace));
        }

        return entries;
    }

    private static string GetShortAttributeName(string fullName)
    {
        var lastDot = fullName.LastIndexOf('.');
        var shortName = lastDot > 0 ? fullName[(lastDot + 1)..] : fullName;
        return shortName.EndsWith("Attribute") ? shortName[..^9] : shortName;
    }
}
