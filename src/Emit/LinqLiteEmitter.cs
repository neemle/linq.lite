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
    public const int ContractVersion = 1;

    /// <summary>Read at run time: the embedding generator compares it with the constant it was compiled against.</summary>
    public static int LoadedContractVersion => ContractVersion;

    /// <summary>The name of the class that holds the helpers of a rewritten compilation.</summary>
    public const string HelperClassName = "LinqLiteGenerated";

    /// <summary>Helper form: one static method of that name for the program. A shape the emitter does not write comes back as a diagnostic and no code.</summary>
    public static EmittedQuery BuildHelper(Program program, string methodName, EmitOptions options)
    {
        try
        {
            var method = ComposerLowering.LowerHelper(program, methodName, options);
            var callee = Cs.RawExpression("global::" + HelperClassName + "." + methodName);
            return new EmittedQuery(new CsBody(), callee, [method], [.. program.Requires.Select(r => r.FullName)], []);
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
}
