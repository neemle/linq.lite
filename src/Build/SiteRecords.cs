using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;

namespace LinqLite.Build;

// Reads the records the generated code declares; a record that cannot be read is a chain that is left.
internal static class SiteRecords
{
    private const string Namespace = "Neemle.LinqLite.Generated";

    private const string Name = "QuerySiteAttribute";

    private const string GateName = "QueryGateAttribute";

    private const int Prolog = 1;

    private const int Version = 1;

    public static void Read(MetadataReader reader, List<SiteRecord> records, List<ChainPatch> unread)
    {
        foreach (var attribute in OnMethods(reader, Name))
        {
            Add(reader, attribute, records, unread);
        }
    }

    // The gate methods of the image, by the chain each one answers for.
    public static ILookup<string, MethodDefinitionHandle> Gates(MetadataReader reader) => OnMethods(reader, GateName)
        .Select(attribute => (Blob: reader.GetBlobReader(attribute.Value), attribute.Parent))
        .Select(gate => (Chain: Chain(gate.Blob), Method: (MethodDefinitionHandle)gate.Parent))
        .ToLookup(gate => gate.Chain, gate => gate.Method);

    private static string Chain(BlobReader blob) =>
        blob.ReadUInt16() == Prolog ? blob.ReadSerializedString() ?? string.Empty : string.Empty;

    private static IEnumerable<CustomAttribute> OnMethods(MetadataReader reader, string name) =>
        reader.CustomAttributes.Select(reader.GetCustomAttribute).Where(attribute =>
            attribute.Parent.Kind == HandleKind.MethodDefinition && IsNamed(reader, attribute.Constructor, name));

    private static void Add(
        MetadataReader reader,
        CustomAttribute attribute,
        List<SiteRecord> records,
        List<ChainPatch> unread)
    {
        var standIn = (MethodDefinitionHandle)attribute.Parent;
        var blob = reader.GetBlobReader(attribute.Value);
        var name = reader.GetString(reader.GetMethodDefinition(standIn).Name);
        if (blob.ReadUInt16() != Prolog || blob.ReadInt32() is var version && version != Version)
        {
            unread.Add(new ChainPatch(name, "the record has an unknown version"));
            return;
        }

        var fields = (blob.ReadSerializedString() ?? string.Empty).Split(';');
        var record = fields.Length == SiteRecord.Fields ? new SiteRecord(standIn, fields) : null;
        if (record is { Readable: true })
        {
            records.Add(record);
            return;
        }

        unread.Add(new ChainPatch(fields.Length > 1 ? fields[0] : name, "the record data cannot be read"));
    }

    private static bool IsNamed(MetadataReader reader, EntityHandle constructor, string expected)
    {
        var type = constructor.Kind == HandleKind.MethodDefinition
            ? reader.GetMethodDefinition((MethodDefinitionHandle)constructor).GetDeclaringType()
            : default;
        if (type.IsNil)
        {
            return false;
        }

        var definition = reader.GetTypeDefinition(type);
        var name = reader.GetString(definition.Name);
        return (name == expected || name.EndsWith("__" + expected, StringComparison.Ordinal))
            && IsGenerated(reader.GetString(definition.Namespace));
    }

    private static bool IsGenerated(string space) =>
        space == Namespace || space.StartsWith(Namespace + ".", StringComparison.Ordinal);
}
