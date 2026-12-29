using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The types a document declares, and the framework's types its imports name without a namespace.
internal sealed class ModelTypes
{
    private static readonly string[] Imported =
        [.. Emitter.Imports.Select(import => import + ".")];

    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "bool", "byte", "sbyte", "short", "ushort", "int", "uint", "long", "ulong", "char", "float", "double",
        "decimal", "string", "object", "void", "nint", "nuint", "dynamic", "var", "_", "System", "global",
    };

    private static readonly string[] OfObject = ["Equals", "ReferenceEquals", "GetHashCode", "ToString", "GetType"];

    private readonly ILookup<string, CsTypeDeclaration> _declared;
    private readonly HashSet<string> _aliases;

    private ModelTypes(ILookup<string, CsTypeDeclaration> declared, HashSet<string> aliases)
    {
        _declared = declared;
        _aliases = aliases;
    }

    public static ModelTypes Of(CsDocument document)
    {
        var nodes = All(document).ToList();
        var declared = nodes.OfType<CsTypeDeclaration>().ToLookup(type => type.Name, StringComparer.Ordinal);
        var aliases = nodes.OfType<CsUsing>().Select(one => one.Alias).OfType<string>();
        return new ModelTypes(declared, new HashSet<string>(aliases, StringComparer.Ordinal));
    }

    public bool Declares(string name) => _declared.Contains(name);

    public static bool IsSimple(string name) =>
        name.Length > 0 && name.All(letter => char.IsLetterOrDigit(letter) || letter is '_' or '@');

    public bool Names(string name, int arity) =>
        Keywords.Contains(name)
        || _aliases.Contains(name)
        || Declares(name)
        || Imported.Any(import => typeof(object).Assembly.GetType(
            import + name + (arity == 0 ? string.Empty : "`" + arity)) is not null);

    public IEnumerable<string> Members(CsTypeDeclaration type) =>
        Line(type).SelectMany(one => one.Members.SelectMany(MemberNames));

    public bool Open(CsTypeDeclaration type) => Line(type)
        .SelectMany(one => one.BaseTypes)
        .Any(parent => Simple(parent) is var name && !Declares(name) && !IsInterface(name));

    public bool Has(string type, string member) =>
        OfObject.Contains(member)
        || _declared[type].Any(one => Open(one) || Members(one).Contains(member));

    public static string Simple(CsType type) =>
        type.Form is TypeForm.Generic && type.Element is { } element ? Simple(element)
        : type.Name.Substring(type.Name.LastIndexOfAny(['.', ':']) + 1);

    public static string? Unqualified(CsType type) =>
        type.Form is TypeForm.Generic && type.Element is { } element ? Unqualified(element)
        : IsSimple(type.Name) ? type.Name
        : null;

    private static bool IsInterface(string name) => name.Length > 1 && name[0] == 'I' && char.IsUpper(name[1]);

    private static IEnumerable<string> MemberNames(CsMember member) =>
        member is CsField field
            ? field.AdditionalVariables.Select(variable => variable.Name).Prepend(field.Name)
            : [member.Name];

    private IEnumerable<CsTypeDeclaration> Line(CsTypeDeclaration type)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal) { type.Name };
        var next = new Queue<CsTypeDeclaration>([type]);
        while (next.Count > 0)
        {
            var one = next.Dequeue();
            yield return one;
            foreach (var parent in one.BaseTypes.Select(Simple).Where(seen.Add))
            {
                foreach (var declaration in _declared[parent])
                {
                    next.Enqueue(declaration);
                }
            }
        }
    }

    private static IEnumerable<CsNode> All(CsNode root)
    {
        var next = new Stack<CsNode>([root]);
        while (next.Count > 0)
        {
            var node = next.Pop();
            yield return node;
            if (node is CsDocument or CsNamespace or CsTypeDeclaration)
            {
                foreach (var child in node.Children)
                {
                    next.Push(child);
                }
            }
        }
    }
}
