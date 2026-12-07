using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

// A metadata-only managed assembly (no method bodies): a module, an assembly and member references written exactly as a compiler would write a call to a static method.
internal static class MetadataFixture
{
    // One member reference: the assembly the declaring type is scoped to (name and identity key), the type, the member, and whether the key is the full public key or its token.
    internal sealed record Member(string Assembly, byte[] Key, bool FullKey, string Namespace, string Type, string Name)
    {
        // The real framework identity of the running System.Linq (the full key or the token a compiler would write).
        internal static Member Framework(string type, string name, bool fullKey, string assembly = "System.Linq", string @namespace = "System.Linq")
        {
            var identity = typeof(Enumerable).Assembly.GetName();
            var key = (fullKey ? identity.GetPublicKey() : identity.GetPublicKeyToken()) ?? throw new InvalidOperationException("the framework assembly has no strong name");
            if (key.Length == 0) throw new InvalidOperationException("the framework assembly key is empty");
            return new Member(assembly, key, fullKey, @namespace, type, name);
        }
    }

    internal static void Write(string path, IReadOnlyList<Member>? members = null, int unrelatedRows = 0)
    {
        var metadata = new MetadataBuilder();
        var name = metadata.GetOrAddString("AuditMetadataFixture");
        metadata.AddModule(0, name, metadata.GetOrAddGuid(new Guid("c7adc357-11ef-4e16-8a48-1a89762b272c")), default, default);
        metadata.AddAssembly(name, new Version(1, 0, 0, 0), default, default, 0, default);
        metadata.AddTypeDefinition(TypeAttributes.NotPublic, default, metadata.GetOrAddString("<Module>"), default, MetadataTokens.FieldDefinitionHandle(1), MetadataTokens.MethodDefinitionHandle(1));

        var core = AssemblyReference(typeof(object).Assembly.GetName().Name!, typeof(object).Assembly.GetName().GetPublicKeyToken()!, fullKey: false);
        // Static (int, int) -> IEnumerable<int>, a plain MemberRef (no MethodSpec): the shape of a non-generic call such as Enumerable.Range.
        var enumerable = metadata.AddTypeReference(core, metadata.GetOrAddString("System.Collections.Generic"), metadata.GetOrAddString("IEnumerable`1"));
        var typeRef = checked((byte)((MetadataTokens.GetRowNumber(enumerable) << 2) | 1));
        var signature = metadata.GetOrAddBlob(new byte[] { 0x00, 0x02, 0x15, 0x12, typeRef, 0x01, 0x08, 0x08, 0x08 });

        if (unrelatedRows != 0)
        {
            var console = metadata.AddTypeReference(core, metadata.GetOrAddString("System"), metadata.GetOrAddString("Console"));
            for (var i = 0; i < unrelatedRows; i++) metadata.AddMemberReference(console, metadata.GetOrAddString($"Probe{i:D4}"), signature);
        }
        foreach (var member in members ?? [])
        {
            var scope = AssemblyReference(member.Assembly, member.Key, member.FullKey);
            var type = metadata.AddTypeReference(scope, metadata.GetOrAddString(member.Namespace), metadata.GetOrAddString(member.Type));
            metadata.AddMemberReference(type, metadata.GetOrAddString(member.Name), signature);
        }

        var pe = new ManagedPEBuilder(new PEHeaderBuilder(imageCharacteristics: Characteristics.ExecutableImage | Characteristics.Dll), new MetadataRootBuilder(metadata), new BlobBuilder());
        var image = new BlobBuilder();
        pe.Serialize(image);
        using var file = new FileStream(path, FileMode.Create);
        image.WriteContentTo(file);

        AssemblyReferenceHandle AssemblyReference(string assembly, byte[] key, bool fullKey) =>
            metadata.AddAssemblyReference(metadata.GetOrAddString(assembly), new Version(10, 0, 0, 0), default, metadata.GetOrAddBlob(key), fullKey ? AssemblyFlags.PublicKey : 0, default);
    }
}
