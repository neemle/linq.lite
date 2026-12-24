using System;
using System.Collections.Generic;
using System.Reflection.Metadata;

namespace LinqLite.Build;

// Reads the records the generated code declares; a record that cannot be read is a chain that is left.
internal static class SiteRecords
{
    private const string Namespace = "Neemle.LinqLite.Generated";

    private const string Name = "QuerySiteAttribute";

    private const int Prolog = 1;

    private const int Version = 1;

    public static void Read(MetadataReader reader, List<SiteRecord> records, List<ChainPatch> unread)
    {
        foreach (var handle in reader.CustomAttributes)
        {
            var attribute = reader.GetCustomAttribute(handle);
            if (attribute.Parent.Kind == HandleKind.MethodDefinition && IsSite(reader, attribute.Constructor))
            {
                Add(reader, attribute, records, unread);
            }
        }
    }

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

    private static bool IsSite(MetadataReader reader, EntityHandle constructor)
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
        return (name == Name || name.EndsWith("__" + Name, StringComparison.Ordinal))
            && IsGenerated(reader.GetString(definition.Namespace));
    }

    private static bool IsGenerated(string space) =>
        space == Namespace || space.StartsWith(Namespace + ".", StringComparison.Ordinal);
}
