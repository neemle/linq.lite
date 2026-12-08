// The query plan of docs/design-stage-composition.md, 3.1: what the front reads from a call chain, and what a programmatic front builds, before any BCL rule is applied.
namespace Neemle.LinqLite.Core.Plan;

/// <summary>The id of a site: the number the front gives a chain and, for a terminal nested in another query (2.6), the ordinal of the inner one under its parent. Nested ids cannot collide with outer ones.</summary>
public readonly record struct SiteId(int Number, int Ordinal = 0)
{
    public static SiteId Nested(SiteId parent, int ordinal) => new(parent.Number, ordinal);

    public bool IsNested => Ordinal != 0;

    public override string ToString() => IsNested ? $"{Number}.{Ordinal}" : Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
