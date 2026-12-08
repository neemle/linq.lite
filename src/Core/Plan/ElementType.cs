// The query plan of docs/design-stage-composition.md, 3.1: what the front reads from a call chain, and what a programmatic front builds, before any BCL rule is applied.
namespace Neemle.LinqLite.Core.Plan;

/// <summary>A type of the chain as the target language spells it. A type parameter of the enclosing method is named, not spelled (8.1): the helper form declares it. Core never parses the text.</summary>
public sealed record ElementType(string Display, bool IsTypeParameter = false)
{
    public static ElementType Parameter(string name) => new(name, true);

    public override string ToString() => Display;
}
