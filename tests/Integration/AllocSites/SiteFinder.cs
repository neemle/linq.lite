using System.Reflection.Emit;

namespace LinqLite.Integration;

public sealed class SiteFinder(IlImage image, TokenResolver resolver, TypeKinds kinds, OwnCode own)
{
    private readonly TypeHierarchy _hierarchy = new(image, resolver);

    public MethodScan Find(ImageMethod method)
    {
        var scan = new MethodScan();
        for (var index = 0; index < method.Code.Length; index++)
        {
            Read(method, index, scan);
        }

        return scan;
    }

    public IReadOnlyList<int> Called(IlInstruction instruction)
    {
        var code = instruction.Code;
        if (code != OpCodes.Call && code != OpCodes.Callvirt)
        {
            return [];
        }

        var target = resolver.Member(instruction.Operand);
        if (!own.Has(target.TypeId) || target.Method < 0)
        {
            return [];
        }

        return code == OpCodes.Callvirt ? _hierarchy.Targets(target.Method) : [target.Method];
    }

    private void Read(ImageMethod method, int index, MethodScan scan)
    {
        var instruction = method.Code[index];
        var code = instruction.Code;
        if (code == OpCodes.Newobj)
        {
            Created(method, index, scan);
        }
        else if (code == OpCodes.Newarr || code == OpCodes.Box || code == OpCodes.Constrained)
        {
            Typed(instruction, index, scan);
        }
        else if (code == OpCodes.Call || code == OpCodes.Callvirt || code == OpCodes.Ldftn
            || code == OpCodes.Ldvirtftn)
        {
            Invoked(instruction, index, scan);
        }

        Initialized(method, index, scan);
    }

    private void Typed(IlInstruction instruction, int index, MethodScan scan)
    {
        var type = resolver.TypeOperand(instruction.Operand);
        var parameter = type.Name.StartsWith('!');
        if (instruction.Code == OpCodes.Newarr)
        {
            scan.Sites.Add(new LocalSite(index, SiteKind.ArrayCreation, TypeCategory.None, type.Name));
        }
        else if (instruction.Code == OpCodes.Constrained)
        {
            if (parameter)
            {
                scan.Sites.Add(new LocalSite(index, SiteKind.PossibleBox, TypeCategory.None, type.Name));
            }
        }
        else if (parameter || kinds.IsValueType(type.Name, TokenResolver.Owner(type)))
        {
            scan.Sites.Add(new LocalSite(index, SiteKind.Boxing, TypeCategory.None, type.Name));
        }
    }

    private void Created(ImageMethod method, int index, MethodScan scan)
    {
        var target = resolver.Member(method.Code[index].Operand);
        if (own.Has(target.TypeId) && target.Method >= 0)
        {
            scan.Edges.Add(new CallEdge(index, target.Method, string.Empty));
        }

        if (target.Type.EndsWith(']'))
        {
            scan.Sites.Add(new LocalSite(index, SiteKind.ArrayCreation, TypeCategory.None, target.Type));
        }
        else if (!kinds.IsValueType(target.Type, target.TypeId))
        {
            var binds = index > 0 && (method.Code[index - 1].Code == OpCodes.Ldftn
                || method.Code[index - 1].Code == OpCodes.Ldvirtftn);
            var site = binds && kinds.IsDelegate(target.Type, target.TypeId)
                ? new LocalSite(index, SiteKind.DelegateCreation, TypeCategory.None, target.Type)
                : new LocalSite(index, SiteKind.Creation, Category(target), target.Type);
            scan.Sites.Add(site);
        }
    }

    private TypeCategory Category(MemberTarget target)
    {
        var generated = own.Has(target.TypeId);
        var simple = target.Type[(target.Type.LastIndexOf('+') + 1)..];
        if (generated && simple.StartsWith("<>c", StringComparison.Ordinal))
        {
            return TypeCategory.Closure;
        }

        if (kinds.IsException(target.Type, target.TypeId))
        {
            return TypeCategory.Exception;
        }

        return generated ? TypeCategory.Generated : TypeCategory.External;
    }

    private void Invoked(IlInstruction instruction, int index, MethodScan scan)
    {
        var target = resolver.Member(instruction.Operand);
        if (target.Member == "Invoke" && kinds.IsDelegate(target.Type, target.TypeId))
        {
            scan.Sites.Add(new LocalSite(index, SiteKind.UserDelegate, TypeCategory.None, target.Type));
        }
        else if (own.Has(target.TypeId))
        {
            Followed(instruction, index, target, scan);
        }
        else
        {
            Boundary(index, target, scan);
        }
    }

    private void Followed(IlInstruction instruction, int index, MemberTarget target, MethodScan scan)
    {
        var bound = instruction.Code == OpCodes.Ldftn || instruction.Code == OpCodes.Ldvirtftn;
        var dispatched = instruction.Code == OpCodes.Callvirt || instruction.Code == OpCodes.Ldvirtftn;
        IReadOnlyList<int> targets = target.Method < 0 ? []
            : dispatched ? _hierarchy.Targets(target.Method) : [target.Method];
        if (targets.Count == 0)
        {
            scan.Unknown.Add(target.Text + " (no body in generated code)");
        }

        foreach (var method in targets)
        {
            var via = bound ? "via delegate" : method == target.Method ? string.Empty : "via virtual";
            scan.Edges.Add(new CallEdge(index, method, via));
        }
    }

    private static void Boundary(int index, MemberTarget target, MethodScan scan)
    {
        switch (BoundaryTable.Classify(target.Type, target.Member))
        {
            case CalleeClass.Allocating:
                scan.Sites.Add(new LocalSite(index, SiteKind.AllocatingCall, TypeCategory.None, target.Text));
                break;
            case CalleeClass.StringBuilding:
                scan.Sites.Add(new LocalSite(index, SiteKind.StringBuilding, TypeCategory.None, target.Text));
                break;
            case CalleeClass.Unknown:
                scan.Unknown.Add(target.Text);
                break;
        }
    }

    private void Initialized(ImageMethod method, int index, MethodScan scan)
    {
        var instruction = method.Code[index];
        if (instruction.Code.OperandType is not (OperandType.InlineField or OperandType.InlineMethod))
        {
            return;
        }

        var target = resolver.Member(instruction.Operand);
        if (!own.Has(target.TypeId))
        {
            return;
        }

        foreach (var initializer in image.Types[target.TypeId].Methods)
        {
            if (initializer != method.Id && image.Methods[initializer].Name == ".cctor")
            {
                scan.Edges.Add(new CallEdge(index, initializer, "via type initializer"));
            }
        }
    }
}
