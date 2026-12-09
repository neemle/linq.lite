// The one identity of framework LINQ (ARCHITECT decisions on LINQ-8 and LINQ-13): namespace System.Linq, one of four classes, defined in one of the framework
// assemblies with the Microsoft .NET libraries public key token. The source audit (QueryPlanner), the final audit of the emitted assembly (Audit) and the
// Verify gate all read it from here; a type of a project or library with the same name is not framework LINQ (FR-020 last sentence).
internal static class FrameworkLinq
{
    internal const string Namespace = "System.Linq";
    internal static readonly string[] Types = ["Enumerable", "Queryable", "ParallelEnumerable", "AsyncEnumerable"];
    internal static readonly string[] Assemblies = ["System.Linq", "System.Linq.Queryable", "System.Linq.Parallel", "System.Linq.AsyncEnumerable", "System.Core"];
    internal static readonly byte[] KeyToken = [0xb0, 0x3f, 0x5f, 0x7f, 0x11, 0xd5, 0x0a, 0x3a];
    // System.Private.CoreLib: where the implementation assemblies (the compiler host's references) define StringComparer and EqualityComparer<T>; the reference assemblies forward them under KeyToken.
    internal static readonly byte[] CoreLibKeyToken = [0x7c, 0xec, 0x85, 0xd7, 0xbe, 0xa7, 0x79, 0x8e];

    // An assembly of the framework: signed with the key of the Microsoft .NET libraries (the reference assemblies)
    // or the key of System.Private.CoreLib (the implementation).
    internal static bool IsFrameworkAssembly(ReadOnlySpan<byte> publicKeyToken) =>
        publicKeyToken.SequenceEqual(KeyToken) || publicKeyToken.SequenceEqual(CoreLibKeyToken);

    internal static bool IsFramework(string @namespace, string type, string assembly, ReadOnlySpan<byte> publicKeyToken) =>
        @namespace == Namespace && Types.Contains(type) && Assemblies.Contains(assembly) && publicKeyToken.SequenceEqual(KeyToken);

    // sync = Enumerable, queryable = Queryable, parallel = ParallelEnumerable, async = AsyncEnumerable (the family field of the report).
    internal static string Family(string type) => type switch { "Queryable" => "queryable", "ParallelEnumerable" => "parallel", "AsyncEnumerable" => "async", _ => "sync" };
}
