using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Microsoft.Extensions.Logging;

namespace Scribe.Reflection;

/// <summary>
/// Secure assembly metadata analyzer using PE metadata reading without code execution.
/// Focuses on essential functionality with minimal complexity.
/// </summary>
public sealed class MetadataAnalyzer : IDisposable
{
    private const int TIMEOUT_CHECK_INTERVAL = 10;
    private const int MAX_ATTRIBUTE_BLOB_LENGTH = 64 * 1024;

    private readonly MetadataReader metadataReader;
    private readonly PEReader peReader;
    private readonly FileStream assemblyStream;
    private readonly SecurityPolicy securityPolicy;
    private readonly ILogger? logger;
    private bool disposed;

    public MetadataAnalyzer(string assemblyPath) : this(assemblyPath, SecurityPolicy.Default) { }

    public MetadataAnalyzer(string assemblyPath, SecurityPolicy securityPolicy) : this(assemblyPath, securityPolicy, null) { }

    public MetadataAnalyzer(string assemblyPath, SecurityPolicy securityPolicy, ILogger? logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assemblyPath);
        ArgumentNullException.ThrowIfNull(securityPolicy);

        this.securityPolicy = securityPolicy;
        this.logger = logger;

        // Single consolidated security validation
        ValidateAssemblyAccess(assemblyPath, securityPolicy);

        try
        {
            LogIfEnabled("ASSEMBLY_ACCESS_ATTEMPT", assemblyPath, "STARTED");

            assemblyStream = new FileStream(assemblyPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            peReader = new PEReader(assemblyStream);
            metadataReader = peReader.GetMetadataReader();

            LogIfEnabled("ASSEMBLY_ACCESS_SUCCESS", assemblyPath, "SUCCESS");
        }
        catch (Exception ex)
        {
            LogIfEnabled("ASSEMBLY_ACCESS_FAILED", assemblyPath, "FAILED", ex.GetType().Name);

            try { peReader?.Dispose(); } catch { }
            try { assemblyStream?.Dispose(); } catch { }

            throw AssemblyValidator.CreateSecureException(ex, assemblyPath, "assembly loading");
        }
    }

    public IEnumerable<MetadataEntry> ExtractMetadata(AccessibilityFilter accessFilter = AccessibilityFilter.PublicOnly)
        => ExtractMetadata(securityPolicy.MaxAnalysisTime, accessFilter);

    public IEnumerable<MetadataEntry> ExtractMetadata(TimeSpan timeout, AccessibilityFilter accessFilter = AccessibilityFilter.PublicOnly)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        
        var startTime = DateTime.UtcNow;
        var itemCount = 0;

        foreach (var typeHandle in metadataReader.TypeDefinitions)
        {
            if (++itemCount % TIMEOUT_CHECK_INTERVAL == 0 && CheckTimeout(startTime, timeout, itemCount))
                yield break;

            var typeDefinition = metadataReader.GetTypeDefinition(typeHandle);

            if (!ShouldIncludeType(typeDefinition, accessFilter))
                continue;

            var namespaceName = metadataReader.GetString(typeDefinition.Namespace);
            var typeName = metadataReader.GetString(typeDefinition.Name);

            // Emit type entry
            yield return CreateEntry(MetadataEntryType.Type, typeName, namespaceName, typeName,
                CreateTypeProperties(typeDefinition));

            // Emit all members inline - no separate extraction methods
            foreach (var entry in ExtractAllMembers(typeDefinition, namespaceName, typeName, accessFilter))
                yield return entry;
        }
    }

    private IEnumerable<MetadataEntry> ExtractAllMembers(TypeDefinition typeDefinition, string namespaceName, string typeName, AccessibilityFilter accessFilter)
    {
        // Properties
        foreach (var propertyHandle in typeDefinition.GetProperties())
        {
            var propertyDefinition = metadataReader.GetPropertyDefinition(propertyHandle);
            var propertyName = metadataReader.GetString(propertyDefinition.Name);

            yield return CreateEntry(MetadataEntryType.Property, typeName, namespaceName, propertyName,
                new() { [nameof(PropertyNode.PropertyType)] = GetBasicTypeInfo(propertyDefinition.Signature) });

            foreach (var attr in ExtractAttributes(propertyDefinition.GetCustomAttributes(), namespaceName, typeName, nameof(PropertyNode), propertyName))
                yield return attr;
        }

        // Methods
        foreach (var methodHandle in typeDefinition.GetMethods())
        {
            var methodDefinition = metadataReader.GetMethodDefinition(methodHandle);
            var methodName = metadataReader.GetString(methodDefinition.Name);

            if (IsCompilerGenerated(methodName) || !ShouldIncludeMethod(methodDefinition, accessFilter))
                continue;

            var methodAttrs = methodDefinition.Attributes;
            yield return CreateEntry(MetadataEntryType.Method, typeName, namespaceName, methodName, new()
            {
                [nameof(MethodNode.Accessibility)] = GetAccessibility(methodAttrs),
                [nameof(MethodNode.IsStatic)] = (methodAttrs & MethodAttributes.Static) != 0,
                [nameof(MethodNode.IsConstructor)] = methodName is ".ctor" or ".cctor"
            });

            foreach (var attr in ExtractAttributes(methodDefinition.GetCustomAttributes(), namespaceName, typeName, nameof(MethodNode), methodName))
                yield return attr;
        }

        // Type attributes
        foreach (var attr in ExtractAttributes(typeDefinition.GetCustomAttributes(), namespaceName, typeName, nameof(TypeNode), null))
            yield return attr;
    }

    private static MetadataEntry CreateEntry(MetadataEntryType entryType, string typeName, string namespaceName, string? memberName, Dictionary<string, object?> properties)
        => new()
        {
            EntryType = entryType,
            TypeName = typeName,
            Namespace = namespaceName,
            MemberName = memberName,
            Properties = properties
        };

    private IEnumerable<MetadataEntry> ExtractAttributes(CustomAttributeHandleCollection attributeHandles, string namespaceName, string typeName, string targetKind, string? memberName)
    {
        foreach (var attributeHandle in attributeHandles)
        {
            var customAttribute = metadataReader.GetCustomAttribute(attributeHandle);
            var attributeTypeName = GetAttributeTypeName(customAttribute.Constructor);

            if (string.IsNullOrEmpty(attributeTypeName))
                continue;

            var properties = new Dictionary<string, object?>
            {
                [nameof(AttributeNode.TypeName)] = attributeTypeName,
                [nameof(AttributeNode.TargetKind)] = targetKind,
                [nameof(AttributeNode.TargetMemberName)] = memberName
            };

            // Add attribute values
            foreach (var kvp in DecodeAttributeValues(customAttribute))
                properties[kvp.Key] = kvp.Value;

            yield return CreateEntry(MetadataEntryType.Attribute, typeName, namespaceName,
                AttributeNode.GetShortAttributeName(attributeTypeName), properties);
        }
    }

    private static bool IsCompilerGenerated(string methodName) => methodName.StartsWith('<') || methodName.Contains("$");

    private bool ShouldIncludeType(TypeDefinition typeDefinition, AccessibilityFilter accessFilter)
    {
        var visibility = typeDefinition.Attributes & TypeAttributes.VisibilityMask;
        return accessFilter.ShouldIncludeType(
            visibility == TypeAttributes.Public || visibility == TypeAttributes.NestedPublic,
            visibility == TypeAttributes.NotPublic || visibility == TypeAttributes.NestedAssembly,
            visibility == TypeAttributes.NestedFamily || visibility == TypeAttributes.NestedFamORAssem);
    }

    private bool ShouldIncludeMethod(MethodDefinition methodDefinition, AccessibilityFilter accessFilter)
    {
        var attrs = methodDefinition.Attributes;
        return accessFilter.ShouldIncludeMember(
            (attrs & MethodAttributes.Public) != 0,
            (attrs & MethodAttributes.Assembly) != 0,
            (attrs & MethodAttributes.Family) != 0,
            (attrs & MethodAttributes.Private) != 0);
    }

    private Dictionary<string, object?> CreateTypeProperties(TypeDefinition typeDefinition)
    {
        var attrs = typeDefinition.Attributes;
        var visibility = attrs & TypeAttributes.VisibilityMask;
        var semantics = attrs & TypeAttributes.ClassSemanticsMask;

        var typeKind = semantics switch
        {
            TypeAttributes.Interface => "Interface",
            TypeAttributes.Class when IsSpecialType(typeDefinition, "System.Enum") => "Enum",
            TypeAttributes.Class when IsSpecialType(typeDefinition, "System.ValueType") => "Struct",
            TypeAttributes.Class => "Class",
            _ => "Unknown"
        };

        return new()
        {
            [nameof(TypeNode.TypeKind)] = typeKind,
            [nameof(TypeNode.IsPublic)] = visibility is TypeAttributes.Public or TypeAttributes.NestedPublic,
            [nameof(TypeNode.IsAbstract)] = (attrs & TypeAttributes.Abstract) != 0,
            [nameof(TypeNode.IsSealed)] = (attrs & TypeAttributes.Sealed) != 0
        };
    }

    // UNIFIED: Single method for all name resolution
    private string GetFullTypeName(EntityHandle handle)
    {
        try
        {
            return handle.Kind switch
            {
                HandleKind.TypeDefinition => BuildTypeName(metadataReader.GetTypeDefinition((TypeDefinitionHandle)handle)),
                HandleKind.TypeReference => BuildTypeName(metadataReader.GetTypeReference((TypeReferenceHandle)handle)),
                _ => "Unknown"
            };
        }
        catch { return "Unknown"; }
    }

    private string BuildTypeName(TypeDefinition def) => BuildTypeName(def.Namespace, def.Name);
    private string BuildTypeName(TypeReference tr) => BuildTypeName(tr.Namespace, tr.Name);
    private string BuildTypeName(StringHandle nsHandle, StringHandle nameHandle)
    {
        var ns = metadataReader.GetString(nsHandle);
        var name = metadataReader.GetString(nameHandle);
        return string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";
    }

    private string GetAttributeTypeName(EntityHandle constructorHandle)
    {
        try
        {
            return constructorHandle.Kind switch
            {
                HandleKind.MethodDefinition => GetFullTypeName(metadataReader.GetMethodDefinition((MethodDefinitionHandle)constructorHandle).GetDeclaringType()),
                HandleKind.MemberReference => GetFullTypeName(metadataReader.GetMemberReference((MemberReferenceHandle)constructorHandle).Parent),
                _ => string.Empty
            };
        }
        catch { return string.Empty; }
    }

    private bool IsSpecialType(TypeDefinition typeDefinition, string expectedBaseType)
        => !typeDefinition.BaseType.IsNil && GetFullTypeName(typeDefinition.BaseType) == expectedBaseType;

    private static string GetAccessibility(MethodAttributes attrs)
        => (attrs & MethodAttributes.MemberAccessMask) switch
        {
            MethodAttributes.Public => "Public",
            MethodAttributes.Private => "Private",
            MethodAttributes.Family => "Protected",
            MethodAttributes.Assembly => "Internal",
            MethodAttributes.FamANDAssem => "PrivateProtected",
            MethodAttributes.FamORAssem => "ProtectedInternal",
            _ => "Unknown"
        };

    private string GetBasicTypeInfo(BlobHandle signatureHandle)
    {
        try
        {
            var reader = metadataReader.GetBlobReader(signatureHandle);
            var header = reader.ReadSignatureHeader();
            if (header.Kind != SignatureKind.Property) return "Unknown";

            reader.ReadCompressedInteger(); // param count
            return ((SignatureTypeCode)reader.ReadByte()) switch
            {
                SignatureTypeCode.Boolean => "bool",
                SignatureTypeCode.String => "string",
                SignatureTypeCode.Int32 => "int",
                SignatureTypeCode.Object => "object",
                SignatureTypeCode.Void => "void",
                _ => "Unknown"
            };
        }
        catch { return "Unknown"; }
    }

    private Dictionary<string, object?> DecodeAttributeValues(CustomAttribute customAttribute)
    {
        var result = new Dictionary<string, object?>();
        var valueHandle = customAttribute.Value;

        if (valueHandle.IsNil) return result;

        try
        {
            var blobReader = metadataReader.GetBlobReader(valueHandle);
            if (blobReader.Length > MAX_ATTRIBUTE_BLOB_LENGTH) return result;

            // Use minimal type provider - just for attribute decoding
            var decoded = customAttribute.DecodeValue(MinimalTypeProvider.Instance);

            for (int i = 0; i < decoded.FixedArguments.Length; i++)
                result[$"Arg{i}"] = decoded.FixedArguments[i].Value;

            foreach (var named in decoded.NamedArguments)
                if (!string.IsNullOrEmpty(named.Name))
                    result[named.Name] = named.Value;
        }
        catch { /* Fail silently */ }

        return result;
    }

    private sealed class MinimalTypeProvider : ICustomAttributeTypeProvider<string>
    {
        public static readonly MinimalTypeProvider Instance = new();

        public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode.ToString().ToLowerInvariant();
        public string GetSystemType() => "System.Type";
        public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => "TypeDef";
        public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) => "TypeRef";
        public string GetTypeFromSpecification(MetadataReader reader, TypeSpecificationHandle handle, byte rawTypeKind) => "TypeSpec";
        public string GetSZArrayType(string elementType) => elementType + "[]";
        public string GetPointerType(string elementType) => elementType + "*";
        public string GetByReferenceType(string elementType) => elementType + "&";
        public string GetGenericInstance(string genericType, ImmutableArray<string> typeArguments) => genericType + "<>";
        public string GetGenericMethodParameter(string genericContext, int index) => $"M{index}";
        public string GetGenericTypeParameter(string genericContext, int index) => $"T{index}";
        public string GetModifiedType(string modifierType, string unmodifiedType, bool isRequired) => unmodifiedType;
        public bool IsSystemType(string type) => type == "System.Type";
        public PrimitiveTypeCode GetUnderlyingEnumType(string type) => PrimitiveTypeCode.Int32;
        public string GetTypeFromSerializedName(string name) => name;
    }

    // Essential helpers
    private void ValidateAssemblyAccess(string assemblyPath, SecurityPolicy securityPolicy)
    {
        if (!securityPolicy.AllowPathTraversal && !AssemblyValidator.IsAssemblyPathSafe(assemblyPath))
        {
            LogIfEnabled("PATH_TRAVERSAL_ATTEMPT", assemblyPath, "REJECTED", "Malicious path pattern detected");
            throw new ArgumentException("Invalid assembly path: Path contains potentially malicious patterns.", nameof(assemblyPath));
        }

        if (securityPolicy.EnableIntegrityValidation && !AssemblyValidator.ValidateAssemblyIntegrity(assemblyPath, securityPolicy, logger))
            throw new InvalidOperationException("Assembly failed integrity validation. The file may be corrupted or not a valid .NET assembly.");

        if (!AssemblyValidator.ValidateStrongName(assemblyPath, securityPolicy.RequireStrongName, logger))
            throw new InvalidOperationException("Assembly failed strong name validation.");
    }

    private void LogIfEnabled(string eventType, string? path, string result, string? details = null)
    {
        if (securityPolicy.EnableAuditLogging)
            AssemblyValidator.LogSecurityEvent(logger, eventType, path, result, details);
    }

    private bool CheckTimeout(DateTime startTime, TimeSpan timeout, int itemCount)
    {
        var elapsed = DateTime.UtcNow - startTime;
        if (elapsed <= timeout) return false;

        LogIfEnabled("EXTRACTION_TIMEOUT", null, "TIMEOUT", $"Exceeded {timeout.TotalSeconds}s after {itemCount} items");
        throw new MetadataExtractionTimeoutException(itemCount, elapsed, timeout);
    }

    public void Dispose()
    {
        if (disposed) return;
        try { peReader.Dispose(); } catch { }
        try { assemblyStream.Dispose(); } catch { }
        disposed = true;
    }
}
