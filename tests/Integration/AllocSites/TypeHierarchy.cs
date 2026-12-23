using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;

namespace LinqLite.Integration;

public sealed class TypeHierarchy(IlImage image, TokenResolver resolver)
{
    private readonly Dictionary<int, ImmutableArray<int>> _targets = [];

    public ImmutableArray<int> Targets(int method)
    {
        if (!_targets.TryGetValue(method, out var targets))
        {
            targets = Find(image.Methods[method]);
            _targets.Add(method, targets);
        }

        return targets;
    }

    private ImmutableArray<int> Find(ImageMethod method)
    {
        if (!method.IsVirtual)
        {
            return [method.Id];
        }

        var found = ImmutableArray.CreateBuilder<int>();
        if (!method.Code.IsEmpty)
        {
            found.Add(method.Id);
        }

        foreach (var type in image.Types.Keys.Where(type => type != method.Type).Order())
        {
            if (Ancestors(type).FirstOrDefault(a => a.Type == method.Type) is { Type: > 0 } ancestor
                && Implementation(type, method, ancestor.Arguments) is { } body)
            {
                found.Add(body);
            }
        }

        return found.ToImmutable();
    }

    private int? Implementation(int type, ImageMethod declaration, ImmutableArray<string> arguments)
    {
        if (Explicit(type, declaration.Id) is { } body)
        {
            return body;
        }

        var signature = resolver.Signature(declaration.Id, arguments);
        foreach (var id in image.Types[type].Methods)
        {
            var method = image.Methods[id];
            if (method.IsVirtual && method.Name == declaration.Name && resolver.Signature(id, []) == signature)
            {
                return id;
            }
        }

        return null;
    }

    private int? Explicit(int type, int declaration)
    {
        var definition = image.Metadata.GetTypeDefinition(MetadataTokens.TypeDefinitionHandle(type));
        foreach (var handle in definition.GetMethodImplementations())
        {
            var implementation = image.Metadata.GetMethodImplementation(handle);
            var declared = resolver.Member(MetadataTokens.GetToken(implementation.MethodDeclaration));
            if (declared.Method == declaration)
            {
                return IlImage.Id(implementation.MethodBody);
            }
        }

        return null;
    }

    private IEnumerable<(int Type, ImmutableArray<string> Arguments)> Ancestors(int type)
    {
        var pending = new Queue<(int Type, ImmutableArray<string> Arguments)>(Supers(type, []));
        while (pending.TryDequeue(out var super))
        {
            yield return super;
            foreach (var next in Supers(super.Type, super.Arguments))
            {
                pending.Enqueue(next);
            }
        }
    }

    private IEnumerable<(int Type, ImmutableArray<string> Arguments)> Supers(
        int type,
        ImmutableArray<string> context)
    {
        var metadata = image.Metadata;
        var definition = metadata.GetTypeDefinition(MetadataTokens.TypeDefinitionHandle(type));
        var handles = definition.GetInterfaceImplementations()
            .Select(handle => metadata.GetInterfaceImplementation(handle).Interface)
            .Prepend(definition.BaseType);
        foreach (var handle in handles.Where(handle => !handle.IsNil))
        {
            if (handle.Kind == HandleKind.TypeDefinition)
            {
                yield return (IlImage.Id(handle), []);
            }
            else if (handle.Kind == HandleKind.TypeSpecification
                && Generic((TypeSpecificationHandle)handle, context) is { } super)
            {
                yield return super;
            }
        }
    }

    private (int Type, ImmutableArray<string> Arguments)? Generic(
        TypeSpecificationHandle handle,
        ImmutableArray<string> context)
    {
        var metadata = image.Metadata;
        var blob = metadata.GetBlobReader(metadata.GetTypeSpecification(handle).Signature);
        if (blob.ReadSignatureTypeCode() != SignatureTypeCode.GenericTypeInstance)
        {
            return null;
        }

        blob.ReadByte();
        var generic = blob.ReadTypeHandle();
        var decoder = new SignatureDecoder<SigType, ImmutableArray<string>>(SignatureNames.Instance, metadata, context);
        var count = blob.ReadCompressedInteger();
        var arguments = ImmutableArray.CreateBuilder<string>(count);
        for (var index = 0; index < count; index++)
        {
            arguments.Add(decoder.DecodeType(ref blob).Name);
        }

        return generic.Kind == HandleKind.TypeDefinition ? (IlImage.Id(generic), arguments.ToImmutable()) : null;
    }
}
