using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;

namespace Neemle.LinqLite.Tools;

internal sealed class TypeHierarchy(IlImage image, TokenResolver resolver)
{
    private readonly Dictionary<int, ImmutableArray<int>> _targets = [];

    // Every type under a type of the image, with the arguments it gives that type; read once for the whole image.
    private ILookup<int, (int Type, ImmutableArray<string> Arguments)>? _under;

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

        found.AddRange(Under(method.Type)
            .Select(below => Implementation(below.Type, method, below.Arguments))
            .OfType<int>());
        return found.ToImmutable();
    }

    private IEnumerable<(int Type, ImmutableArray<string> Arguments)> Under(int type)
    {
        _under ??= image.Types.Keys.Order()
            .SelectMany(below => Ancestors(below)
                .Where(above => above.Type != below)
                .DistinctBy(above => above.Type)
                .Select(above => (Above: above.Type, Below: (below, above.Arguments))))
            .ToLookup(pair => pair.Above, pair => pair.Below);
        return _under[type];
    }

    private int? Implementation(int type, ImageMethod declaration, ImmutableArray<string> arguments)
    {
        if (Explicit(type, declaration.Id) is { } body)
        {
            return body;
        }

        var signature = resolver.Signature(declaration.Id, arguments);
        return image.Types[type].Methods
            .Select(id => image.Methods[id])
            .FirstOrDefault(method => method.IsVirtual && method.Name == declaration.Name
                && resolver.Signature(method.Id, []) == signature)?.Id;
    }

    private int? Explicit(int type, int declaration)
    {
        var definition = image.Metadata.GetTypeDefinition(MetadataTokens.TypeDefinitionHandle(type));
        return definition.GetMethodImplementations()
            .Select(handle => image.Metadata.GetMethodImplementation(handle))
            .Where(part => resolver.Member(MetadataTokens.GetToken(part.MethodDeclaration)).Method == declaration)
            .Select(part => (int?)IlImage.Id(part.MethodBody))
            .FirstOrDefault();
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
