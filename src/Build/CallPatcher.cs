using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace LinqLite.Build;

// Gives each query clause call the token of its generated method and opens the gate of its chain: all or none.
public static class CallPatcher
{
    public const string SignedReason = "the assembly is strong-name signed and the step reads no private key";

    public static PatchResult Patch(byte[] image, byte[]? symbols) => PatchFrom(image, () => symbols);

    public static PatchResult PatchFrom(byte[] image, Func<byte[]?> symbols)
    {
        using var file = new PEReader(new MemoryStream(image, false));
        var reader = file.GetMetadataReader();
        var records = new List<SiteRecord>();
        var chains = new List<ChainPatch>();
        SiteRecords.Read(reader, records, chains);
        if (records.Count == 0)
        {
            return new PatchResult(image, false, chains);
        }

        using var provider = Symbols.Open(file, symbols());
        var found = provider?.GetMetadataReader();
        if (Obstacle(image, file, found) is { } cause)
        {
            return Left(image, cause, records, chains);
        }

        var pdb = found!;
        var lambdas = Symbols.At(pdb, records);
        var calls = Delegates.CallsAfter(image, file.PEHeaders, reader, lambdas.Values.SelectMany(found => found));
        var patched = (byte[])image.Clone();
        var changed = false;
        var unread = new HashSet<string>(chains.Select(chain => chain.Chain));
        var gates = SiteRecords.Gates(reader);
        var bodies = reader.MethodDefinitions
            .ToLookup(method => reader.GetMethodDefinition(method).RelativeVirtualAddress);
        foreach (var chain in records.GroupBy(record => record.Chain).Where(chain => !unread.Contains(chain.Key)))
        {
            var edits = new List<(int At, int Token)>();
            var opened = new List<int>();
            var reason = Incomplete(chain.ToList()) ?? chain
                .Select(record => Refusal(image, reader, pdb, record, lambdas[record], calls, edits))
                .FirstOrDefault(refusal => refusal is not null)
                ?? Gate.Refusal(image, file.PEHeaders, reader, gates[chain.Key].ToList(), bodies, opened);
            chains.Add(new ChainPatch(chain.Key, reason));
            if (reason is null)
            {
                changed |= Write(patched, edits);
                changed |= Gate.Open(patched, opened);
            }
        }

        return new PatchResult(changed ? patched : image, changed, chains);
    }

    private static string? Obstacle(byte[] image, PEReader file, MetadataReader? pdb) =>
        StrongName.IsSigned(image) ? SignedReason
        : pdb is null ? "the image has no portable PDB"
        : Symbols.Matches(file, pdb) ? null
        : "the PDB is not the one of this image";

    private static PatchResult Left(byte[] image, string cause, List<SiteRecord> records, List<ChainPatch> chains)
    {
        chains.AddRange(records.Select(record => record.Chain).Distinct()
            .Select(chain => new ChainPatch(chain, cause)));
        return new PatchResult(image, false, chains);
    }

    private static string? Incomplete(IReadOnlyList<SiteRecord> chain) =>
        chain.All(record => record.Links == chain.Count)
        && chain.Select(record => record.Link).Distinct().Count() == chain.Count
            ? null
            : "the records of the chain are not one per link";

    private static string? Refusal(
        byte[] image,
        MetadataReader reader,
        MetadataReader pdb,
        SiteRecord record,
        List<MethodDefinitionHandle> lambdas,
        Dictionary<MethodDefinitionHandle, List<int>> calls,
        List<(int At, int Token)> edits)
    {
        if (lambdas.Count != 1)
        {
            return Symbols.Holds(pdb, record)
                ? lambdas.Count + " methods have a sequence point at " + record.Line + ":" + record.Column
                : "no document of the PDB has the checksum of the record";
        }

        var uses = calls[lambdas[0]];
        if (uses.Count != 1 || uses[0] < 0)
        {
            return uses.Count == 1
                ? "no call follows the ldftn of the clause lambda"
                : uses.Count + " ldftn name the clause lambda";
        }

        var refusal = SiteCall.Refusal(reader, record, MethodCode.Int32(image, uses[0]), out var applied);
        if (refusal is null && !applied)
        {
            edits.Add((uses[0], MetadataTokens.GetToken(record.StandIn)));
        }

        return refusal;
    }

    private static bool Write(byte[] image, List<(int At, int Token)> edits)
    {
        foreach (var (at, token) in edits)
        {
            for (var index = 0; index < 4; index++)
            {
                image[at + index] = unchecked((byte)(token >> (8 * index)));
            }
        }

        return edits.Count > 0;
    }
}
