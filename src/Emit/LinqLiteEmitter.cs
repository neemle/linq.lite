using System.Collections.Immutable;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.CSharpComposer.Rendering;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

/// <summary>The emitter contract (docs/emitter-api.md). The version below is bumped by any change of a named type, member or option.</summary>
public static class LinqLiteEmitter
{
    /// <summary>Inlined at compile time into a generator that embeds the emitter.</summary>
    public const int ContractVersion = 2;

    /// <summary>Read at run time: the embedding generator compares it with the constant it was compiled against.</summary>
    public static int LoadedContractVersion => ContractVersion;

    /// <summary>The name of the class that holds the helpers of a rewritten compilation.</summary>
    public const string HelperClassName = "LinqLiteGenerated";

    /// <summary>Helper form: one static method of that name for the program. A shape the emitter does not write comes back as a diagnostic and no code.</summary>
    public static EmittedQuery BuildHelper(Program program, string methodName, EmitOptions options)
    {
        try
        {
            var (methods, cuts, chain) = ComposerLowering.LowerHelpers(program, methodName, options);
            var callee = Cs.RawExpression("global::" + HelperClassName + "." + methodName);
            var stages = cuts.Select((cut, index) => new EmittedStage(
                "global::" + HelperClassName + "." + ComposerLowering.StageName(methodName, index),
                cut.Parameters, cut.Delegates));
            var requires = program.Requires.Select(r => r.FullName);
            return new EmittedQuery(new CsBody(), callee, [.. methods], [.. requires], [])
            {
                Stages = [.. stages],
                Chain = [.. chain],
            };
        }
        catch (NameClashException clash)
        {
            var problem = new LinqLiteDiagnostic(LinqLiteDiagnosticKind.OutOfScope, clash.Message);
            return new EmittedQuery(new CsBody(), Cs.Id(methodName), [], [], [problem]);
        }
    }

    /// <summary>Renders the helpers of the given queries into one document (one class, one format pass), as the rewrite tool writes them. Composer validates and formats unless the rendering options say otherwise.</summary>
    public static string RenderHelpers(IEnumerable<EmittedQuery> queries, EmitOptions options, RenderOptions? rendering = null)
    {
        var members = queries.SelectMany(q => q.Helpers).Cast<CsMember>().ToArray();
        var file = Cs.Document(options.LanguageVersion).Nullable(options.Nullable);
        file.Class(HelperClassName).Internal().Static().AddRange(members).End();
        return file.Render(rendering);
    }

    /// <summary>
    /// The text of the helper methods of one query alone, with no class around them: for a host that keeps its own class of helpers and puts them in it one by one (the rewrite tool, which trial-compiles each helper as it is accepted). Composer renders,
    /// validates and formats exactly as in <see cref="RenderHelpers"/>.
    /// </summary>
    public static string RenderMembers(EmittedQuery query, EmitOptions options, RenderOptions? rendering = null)
    {
        var text = RenderHelpers([query], options, rendering);
        var open = text.IndexOf('{', text.IndexOf("class " + HelperClassName, StringComparison.Ordinal));
        var close = text.LastIndexOf('}');
        if (open < 0 || close < open) throw new InvalidOperationException("the rendered document has no class body");
        return text[(open + 1)..close].Trim();
    }
}
