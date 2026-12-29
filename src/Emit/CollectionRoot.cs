using System;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A root of a concrete collection type: how that type is written over an element, and what is known of its walk.
public sealed record CollectionRoot(
    string Owner,
    string Nested,
    CollectionWalk Walk,
    string Size,
    bool IsExact,
    bool HoldsCount)
{
    public const string ElementMark = "{0}";

    public static CollectionRoot DerivedList { get; } = new(
        "global::System.Collections.Generic.List<" + ElementMark + ">",
        string.Empty,
        CollectionWalk.Interface,
        "Count",
        true,
        true);

    public static CollectionRoot OwnList { get; } = DerivedList with { Walk = CollectionWalk.OwnList };

    public bool IsOpen { get; init; }

    public string Length => Walk == CollectionWalk.Disposed ? "Count" : Size;

    public bool NamesElement => Owner.Contains(ElementMark, StringComparison.Ordinal);

    public bool IsUnderstood(string element) => TypeText.IsUnderstood(OwnerText(element));

    public string Key(string element) =>
        string.Join("|", OwnerText(element), Nested, Walk, Size, IsExact, HoldsCount, IsOpen);

    internal CsType Type(string element)
    {
        var owner = TypeText.Parse(OwnerText(element));
        return Nested.Length == 0 ? owner : new CsType(Nested) { Form = TypeForm.Nested, Element = owner };
    }

    private string OwnerText(string element) => Owner.Replace(ElementMark, element, StringComparison.Ordinal);
}
