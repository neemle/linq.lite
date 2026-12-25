using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;

namespace Neemle.LinqLite.Tools;

internal sealed class SiteFinder(IlImage image, TokenResolver resolver, TypeKinds kinds, OwnCode own)
{
    private readonly TypeHierarchy _hierarchy = new(image, resolver);

    private readonly SubjectNames _names = new(image, own);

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

    public int Referenced(IlInstruction instruction)
    {
        var code = instruction.Code;
        if (code != OpCodes.Call && code != OpCodes.Callvirt && code != OpCodes.Newobj && code != OpCodes.Ldftn)
        {
            return -1;
        }

        var target = resolver.Member(instruction.Operand);
        return own.Has(target.TypeId) ? -1 : target.Method;
    }

    private void Read(ImageMethod method, int index, MethodScan scan)
    {
        var instruction = method.Code[index];
        var code = instruction.Code;
        if (code == OpCodes.Newobj)
        {
            Created(method.Code[index], index, scan);
        }
        else if (code == OpCodes.Newarr || code == OpCodes.Box || code == OpCodes.Constrained)
        {
            Typed(instruction, index, scan);
        }
        else if (code == OpCodes.Call || code == OpCodes.Callvirt || code == OpCodes.Calli
            || code == OpCodes.Ldftn || code == OpCodes.Ldvirtftn)
        {
            Invoked(instruction, index, scan);
        }

        Initialized(method, index, scan);
    }

    private static LocalSite Site(int index, IlInstruction instruction, string subject, string created) =>
        new(index, new SiteSubject(instruction.Code.Name!.TrimEnd('.'), subject), created);

    private void Typed(IlInstruction instruction, int index, MethodScan scan)
    {
        var type = resolver.TypeOperand(instruction.Operand);
        var parameter = type.Name.StartsWith('!');
        var subject = _names.Type(type.Name, TokenResolver.Owner(type));
        if (instruction.Code == OpCodes.Newarr)
        {
            scan.Sites.Add(Site(index, instruction, subject + "[]", type.Name + "[]"));
        }
        else if (instruction.Code == OpCodes.Constrained)
        {
            if (parameter)
            {
                scan.Sites.Add(Site(index, instruction, subject, type.Name));
            }
        }
        else if (parameter || !kinds.IsReferenceType(type.Name, TokenResolver.Owner(type)))
        {
            scan.Sites.Add(Site(index, instruction, subject, type.Name));
        }
    }

    private void Created(IlInstruction instruction, int index, MethodScan scan)
    {
        var target = resolver.Member(instruction.Operand);
        if (own.Has(target.TypeId) && target.Method >= 0)
        {
            scan.Edges.Add(new CallEdge(index, target.Method, string.Empty));
        }

        if (target.Type.EndsWith(']') || !kinds.IsValueType(target.Type, target.TypeId))
        {
            var subject = _names.Type(target.Type, target.TypeId);
            scan.Sites.Add(Site(index, instruction, subject, target.Type));
        }
    }

    private void Invoked(IlInstruction instruction, int index, MethodScan scan)
    {
        if (instruction.Code == OpCodes.Calli)
        {
            scan.Sites.Add(Site(index, instruction, "function pointer", string.Empty) with { Unclassified = true });
            return;
        }

        var target = resolver.Member(instruction.Operand);
        if (target.Member == "Invoke" && kinds.IsDelegate(target.Type, target.TypeId))
        {
            return;
        }

        if (own.Has(target.TypeId))
        {
            Followed(instruction, index, target, scan);
        }
        else
        {
            Boundary(instruction, index, target, scan);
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
            var subject = target.Text + " (no body in generated code)";
            scan.Sites.Add(Site(index, instruction, subject, string.Empty) with { Unclassified = true });
        }

        foreach (var method in targets)
        {
            var via = bound ? "via delegate" : method == target.Method ? string.Empty : "via virtual";
            scan.Edges.Add(new CallEdge(index, method, via));
        }
    }

    private static void Boundary(IlInstruction instruction, int index, MemberTarget target, MethodScan scan)
    {
        var known = LibraryTable.Classify(target.Type, target.Member);
        if (known is null || known.Class == CalleeClass.Allocating)
        {
            var site = Site(index, instruction, target.Text, string.Empty);
            scan.Sites.Add(site with { Unclassified = known is null });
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

        var initializers = image.Types[target.TypeId].Methods
            .Where(id => id != method.Id && image.Methods[id].Name == ".cctor");
        foreach (var initializer in initializers)
        {
            scan.Edges.Add(new CallEdge(index, initializer, "via type initializer"));
        }
    }
}
