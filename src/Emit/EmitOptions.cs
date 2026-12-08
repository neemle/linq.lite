using System.Collections.Immutable;
using Neemle.CSharpComposer.Model;
using Neemle.CSharpComposer.Rendering;

namespace Neemle.LinqLite.Emit;

/// <summary>
/// What the emitter needs to know about the code it writes into (docs/emitter-api.md). The language version bounds the constructs the lowering may choose, the reserved names are the identifiers in scope in the host,
/// the prefix keeps the generated names of two queries in one method apart, and <see cref="Checked"/> says whether the host compiles in a checked context.
/// </summary>
public sealed record EmitOptions(
    CsLanguageVersion LanguageVersion,
    ImmutableArray<string> ReservedNames,
    string NamePrefix,
    NullableMode Nullable,
    bool Checked,
    InlinePolicy Lambdas)
{
    public const string DefaultNamePrefix = "__ll";

    /// <summary>C# 14, no reserved names, the default prefix, no nullable context, an unchecked host, lambdas as local functions.</summary>
    public static EmitOptions Default { get; } = new(CsLanguageVersion.CSharp14, [], DefaultNamePrefix, NullableMode.Omit, false, InlinePolicy.Inline);
}
