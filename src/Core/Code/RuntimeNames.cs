// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>The names of the support types of the runtime and of the BCL types the rules write, in one place (the library root of the support types is the root of Directory.Build.props).</summary>
public static class RuntimeNames
{
    /// <summary>The support kind of the growth buffer: the full name of the Runtime type.</summary>
    public static readonly SupportKind ArrayBuilderKind = new("Neemle.LinqLite.ArrayBuilder`1");

    public static readonly SupportKind StageValuesKind = new("Neemle.LinqLite.StageValues");

    public const string StageValuesType = "global::Neemle.LinqLite.StageValues";

    public static string ArrayBuilderOf(string element) => "global::Neemle.LinqLite.ArrayBuilder<" + element + ">";

    /// <summary>`Vector<int>`: the vector type of the elision of 3.6.</summary>
    public static readonly string VectorOfInt = "global::System.Numerics.Vector<int>";

    public static string ListOf(string element) => "global::System.Collections.Generic.List<" + element + ">";

    public static string SpanOf(string element) => "global::System.ReadOnlySpan<" + element + ">";
}
