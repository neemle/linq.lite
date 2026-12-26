using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class InterceptionScopeTests
{
    private const string Usage = "[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]";

    private const string AliasLine =
        "using InterceptsLocationAttribute = global::System.Runtime.CompilerServices.InterceptsLocationAttribute;";

    private const string ImportsAndAlias = "    using global::System.Runtime.CompilerServices;\n    " + AliasLine;

    private const string AttributeCopy = """
        namespace System.Runtime.CompilerServices
        {
            [global::System.AttributeUsageAttribute(global::System.AttributeTargets.Method)]
            sealed file class InterceptsLocationAttribute : global::System.Attribute
            {
                public InterceptsLocationAttribute(int version, string data)
                {
                }
            }
        }
        """;

    private static readonly Dictionary<string, string> Forms = new()
    {
        ["non-file with the constructor of the compiler"] =
            "using System;\nnamespace System.Runtime.CompilerServices { " + Usage
            + " public sealed class InterceptsLocationAttribute : Attribute"
            + " { public InterceptsLocationAttribute(int version, string data) { } } }",
        ["non-file with the old three-argument constructor"] =
            "using System;\nnamespace System.Runtime.CompilerServices { " + Usage
            + " public sealed class InterceptsLocationAttribute : Attribute"
            + " { public InterceptsLocationAttribute(string filePath, int line, int character) { } } }",
        ["file-local as another generator would write it"] =
            "using System;\nnamespace System.Runtime.CompilerServices { " + Usage
            + " file sealed class InterceptsLocationAttribute : Attribute"
            + " { public InterceptsLocationAttribute(int version, string data) { } } }",
        ["types of that name in the global and in the generated namespace"] =
            "using System;\n" + Usage + "\ninternal sealed class InterceptsLocationAttribute : Attribute"
            + " { public InterceptsLocationAttribute(int version, string data) { } }\n"
            + "namespace " + Emitter.GeneratedNamespace + " { " + Usage
            + " internal sealed class InterceptsLocationAttribute : Attribute"
            + " { public InterceptsLocationAttribute(int version, string data) { } } }",
    };

    public static TheoryData<string> Declarations => [.. Forms.Keys];

    [Fact]
    public void EveryLocationTheGeneratorEmittedIsInterceptedByAMethodOfAChildNamespace()
    {
        var run = Harness.Generate([DocumentCorpus.Source]);

        var methods = Intercepting(run);

        Assert.Empty(Errors(run));
        Assert.NotEmpty(methods);
        Assert.Equal(GeneratedShapes.Locations(run.Sources).Length, methods.Count);
        Assert.All(methods, method => Assert.StartsWith(
            Emitter.GeneratedNamespace + ".S",
            method.ContainingNamespace.ToDisplayString(),
            StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Declarations))]
    public void AConsumerThatDeclaresTheAttributeItselfBuildsCleanlyAndEverySiteIsStillIntercepted(string form)
    {
        var run = Harness.Generate([DocumentCorpus.Source, Forms[form]]);

        var methods = Intercepting(run);

        Assert.Empty(Errors(run));
        Assert.NotEmpty(methods);
        Assert.Equal(GeneratedShapes.Locations(run.Sources).Length, methods.Count);
    }

    [Fact]
    public void EveryDocumentImportsTheFourNamespacesAndThenTheAttributeUnderItsOwnNameInsideItsNamespace()
    {
        var run = Harness.Generate([DocumentCorpus.Source]);

        Assert.NotEmpty(run.Sources);
        foreach (var source in run.Sources)
        {
            var usings = GeneratedDocuments.Generated(source).Usings;

            Assert.Equal(
                [
                    "global::System",
                    "global::System.Collections",
                    "global::System.Collections.Generic",
                    "global::System.Runtime.CompilerServices",
                    "global::System.Runtime.CompilerServices.InterceptsLocationAttribute",
                ],
                usings.Select(one => one.Name!.ToString()));
            Assert.Single(usings, one => one.Alias is not null);
            Assert.Equal(LocationAttribute.Name, usings[^1].Alias!.Name.ToString());
            Assert.Contains("[InterceptsLocation(", source, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void EveryDocumentKeepsItsOwnAttributeCopyUnchangedAndTheAliasLineAfterTheFourImports()
    {
        var run = Harness.Generate([DocumentCorpus.Source]);

        Assert.NotEmpty(run.Sources);
        foreach (var source in run.Sources.Select(text => text.ReplaceLineEndings("\n")))
        {
            Assert.Contains(AttributeCopy, source, StringComparison.Ordinal);
            Assert.Contains(ImportsAndAlias, source, StringComparison.Ordinal);
            Assert.Equal(1, source.Split(AliasLine).Length - 1);
        }
    }

    [Fact]
    public void TwoDocumentsWhoseHintNamesCollideAreEmittedInTwoNamespacesAndCompileCleanly()
    {
        var plans = PlanCorpus.Of(DocumentCorpus.Source)
            .Where(plan => Emitter.ShareKey(plan) is not null)
            .DistinctBy(Emitter.ShareKey)
            .Take(2)
            .ToList();
        var taken = new HashSet<string>(StringComparer.Ordinal);
        var hints = plans.Select(_ => HintNames.For("one colliding key", taken)).ToList();

        var documents = plans.Zip(hints, (plan, hint) => Emitter.Emit([plan], HintNames.Scope(hint)).Render()).ToList();
        var run = Harness.Compiled([DocumentCorpus.Source, .. documents]);

        Assert.Equal(2, documents.Count);
        var scopes = documents.Select(text => Assert.Single(GeneratedDocuments.Namespaces(text))).ToList();
        Assert.Equal(2, scopes.Distinct().Count());
        Assert.EndsWith("_1", scopes[1], StringComparison.Ordinal);
        Assert.Empty(Errors(run));
        Assert.Equal(GeneratedShapes.Locations(documents).Length, Intercepting(run).Count);
    }

    private static List<IMethodSymbol> Intercepting(GeneratedRun run) =>
    [
        .. run.Output.SyntaxTrees.SelectMany(tree =>
        {
            var model = run.Output.GetSemanticModel(tree);
            return tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Select(call => model.GetInterceptorMethod(call)).OfType<IMethodSymbol>();
        }),
    ];

    private static List<Diagnostic> Errors(GeneratedRun run) =>
    [
        .. run.DriverDiagnostics.Concat(run.Output.GetDiagnostics())
            .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning),
    ];
}
