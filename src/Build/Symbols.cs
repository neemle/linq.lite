using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace LinqLite.Build;

// The portable PDB of one image, beside it or embedded: which method has a sequence point where a record says.
internal static class Symbols
{
    private static readonly Guid Sha1 = new("ff1816ec-aa5e-4d10-87f7-6f4963833460");

    private static readonly Guid Sha256 = new("8829d00f-11b8-4213-878b-770e8597ac16");

    public static MetadataReaderProvider? Open(PEReader file, byte[]? symbols)
    {
        var embedded = file.ReadDebugDirectory()
            .Where(entry => entry.Type == DebugDirectoryEntryType.EmbeddedPortablePdb).ToList();
        if (embedded.Count > 0)
        {
            return file.ReadEmbeddedPortablePdbDebugDirectoryData(embedded[0]);
        }

        return symbols is { Length: > 4 } && symbols[0] == 'B' && symbols[1] == 'S' && symbols[2] == 'J'
            && symbols[3] == 'B'
            ? MetadataReaderProvider.FromPortablePdbImage(ImmutableArray.Create(symbols))
            : null;
    }

    public static bool Matches(PEReader file, MetadataReader pdb)
    {
        var id = pdb.DebugMetadataHeader!.Id;
        var guid = new Guid(id.Take(16).ToArray());
        return file.ReadDebugDirectory().Where(entry => entry.Type == DebugDirectoryEntryType.CodeView)
            .Any(entry => file.ReadCodeViewDebugDirectoryData(entry).Guid == guid);
    }

    public static bool Holds(MetadataReader pdb, SiteRecord record) =>
        pdb.Documents.Any(handle => IsOf(pdb, pdb.GetDocument(handle), record));

    public static Dictionary<SiteRecord, List<MethodDefinitionHandle>> At(
        MetadataReader pdb,
        IReadOnlyList<SiteRecord> records)
    {
        var found = records.ToDictionary(record => record, _ => new List<MethodDefinitionHandle>());
        var anchors = records.ToLookup(record => (record.Line, record.Column));
        foreach (var handle in pdb.MethodDebugInformation)
        {
            var information = pdb.GetMethodDebugInformation(handle);
            foreach (var point in Points(information))
            {
                foreach (var record in anchors[(point.StartLine, point.StartColumn)])
                {
                    Take(pdb, point, record, handle, found[record]);
                }
            }
        }

        return found;
    }

    private static IEnumerable<SequencePoint> Points(MethodDebugInformation information) =>
        information.SequencePointsBlob.IsNil
            ? []
            : information.GetSequencePoints().Where(point => !point.IsHidden);

    private static void Take(
        MetadataReader pdb,
        SequencePoint point,
        SiteRecord record,
        MethodDebugInformationHandle handle,
        List<MethodDefinitionHandle> methods)
    {
        var method = MetadataTokens.MethodDefinitionHandle(MetadataTokens.GetRowNumber(handle));
        if (!methods.Contains(method) && IsOf(pdb, pdb.GetDocument(point.Document), record))
        {
            methods.Add(method);
        }
    }

    private static bool IsOf(MetadataReader pdb, Document document, SiteRecord record)
    {
        var algorithm = document.HashAlgorithm.IsNil ? default : pdb.GetGuid(document.HashAlgorithm);
        var named = record.Algorithm switch
        {
            "SHA1" => algorithm == Sha1,
            "SHA256" => algorithm == Sha256,
            _ => false,
        };
        return named && !document.Hash.IsNil && Hex(pdb.GetBlobBytes(document.Hash)) == record.Checksum;
    }

    private static string Hex(byte[] bytes) => string.Concat(bytes.Select(value => value.ToString("x2")));
}
