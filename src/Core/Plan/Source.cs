// The query plan of docs/design-stage-composition.md, 3.1: what the front reads from a call chain, and what a programmatic front builds, before any BCL rule is applied.
namespace Neemle.LinqLite.Core.Plan;

/// <summary>
/// The source of the chain (the first parameter of the helper) and what the front knows of its static type. The class of the source is what the BCL branches on at run time: an array is indexed, a List is read as a span or through its struct
/// enumerator, a sealed user class implements the interfaces it implements and nothing else, and anything else may be a private iterator of System.Linq (design 3.1 and F1).
/// </summary>
public abstract record Source(ElementType Element)
{
    /// <summary>The static type implements ICollection&lt;T&gt;: `source is ICollection&lt;T&gt;` is true at run time whatever the object.</summary>
    public abstract bool IsCollection { get; }

    /// <summary>The static type implements IList&lt;T&gt;.</summary>
    public abstract bool IsList { get; }

    /// <summary>The run-time object may be a private System.Linq iterator or another class that the static type does not tell (F1).</summary>
    public virtual bool MayBeBclIterator => false;
}

/// <summary>A rank-1 array.</summary>
public sealed record ArraySource(ElementType Element) : Source(Element)
{
    public override bool IsCollection => true;

    public override bool IsList => true;
}

/// <summary>`List&lt;T&gt;` or a class derived from it (the BCL's `is List&lt;T&gt;` is true for both).</summary>
public sealed record ListSource(ElementType Element, bool DerivedAllowed = true) : Source(Element)
{
    public override bool IsCollection => true;

    public override bool IsList => true;
}

/// <summary>A sealed class of the project that implements IList&lt;T&gt; and is no List&lt;T&gt;: no BCL iterator can be that object.</summary>
public sealed record UserSealedIListSource(ElementType Element, string TypeName) : Source(Element)
{
    public override bool IsCollection => true;

    public override bool IsList => true;
}

/// <summary>A sealed class of the project that implements ICollection&lt;T&gt; (and not IList&lt;T&gt;).</summary>
public sealed record UserSealedCollectionSource(ElementType Element, string TypeName) : Source(Element)
{
    public override bool IsCollection => true;

    public override bool IsList => false;
}

/// <summary>Any other source: `IEnumerable&lt;T&gt;`, `IList&lt;T&gt;`, `ICollection&lt;T&gt;`, a type parameter, a class that is not sealed.</summary>
public sealed record OpaqueSource(ElementType Element, bool IsCollection = false, bool IsList = false) : Source(Element)
{
    public override bool IsCollection { get; } = IsCollection;

    public override bool IsList { get; } = IsList;

    public override bool MayBeBclIterator => true;
}
